using DbUp;
using MySqlConnector;

namespace Artifact.Sso.MySql.Migrations;

/// <summary>Crea la base de datos si falta y aplica, en orden, los scripts embebidos pendientes.</summary>
public class DataBaseInitializer(string connectionString)
{
    public IReadOnlyList<string> Aplicar()
    {
        CrearBaseSiFalta();
        var resultado = DeployChanges
            .To.MySqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(DataBaseInitializer).Assembly, n => n.EndsWith(".sql", StringComparison.Ordinal))
            .LogToConsole()
            .Build()
            .PerformUpgrade();

        if (!resultado.Successful)
            throw new InvalidOperationException($"Falló el script '{resultado.ErrorScript?.Name}'.", resultado.Error);
        ProtegerAuditoria();
        return resultado.Scripts.Select(s => s.Name).ToList();
    }

    /// <summary>MySQL rechaza cambiar o borrar eventos. Sin permiso para crear triggers queda solo la cadena de sellos, que no lo impide pero lo delata.</summary>
    private void ProtegerAuditoria()
    {
        using var conexion = new MySqlConnection(connectionString);
        conexion.Open();
        foreach (var accion in (string[])["UPDATE", "DELETE"])
        {
            using var orden = new MySqlCommand(
                $"""
                CREATE TRIGGER `auditoria_sin_{accion.ToLowerInvariant()}` BEFORE {accion} ON `auditoria`
                FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'La auditoria no se puede modificar'
                """,
                conexion
            );
            try
            {
                orden.ExecuteNonQuery();
            }
            catch (MySqlException ex) when (ex.Number is 1359 or 1419 or 1142 or 1227) { } // Ya existe, o faltan permisos.
        }
    }

    /// <summary>Indica si MySQL impide modificar la auditoría.</summary>
    public async Task<bool> AuditoriaProtegidaAsync(CancellationToken ct = default) =>
        Convert.ToInt32(
            await EscalarAsync(
                "SELECT COUNT(*) FROM information_schema.TRIGGERS WHERE TRIGGER_SCHEMA = DATABASE() AND EVENT_OBJECT_TABLE = 'auditoria'",
                null,
                ct
            )
        ) == 2;

    /// <summary>Clave del sello, cifrada por la aplicación, o null si aún no hay.</summary>
    public async Task<string?> LeerClaveAuditoriaAsync(CancellationToken ct = default) =>
        await EscalarAsync("SELECT `Clave` FROM `auditoria_cadena` WHERE `Id` = 1", null, ct) as string;

    public Task GuardarClaveAuditoriaAsync(string cifrada, CancellationToken ct = default) =>
        EscalarAsync("UPDATE `auditoria_cadena` SET `Clave` = @valor WHERE `Id` = 1", cifrada, ct);

    private async Task<object?> EscalarAsync(string sql, string? valor, CancellationToken ct)
    {
        await using var conexion = new MySqlConnection(connectionString);
        await conexion.OpenAsync(ct);
        await using var orden = new MySqlCommand(sql, conexion);
        orden.Parameters.AddWithValue("@valor", valor);
        return await orden.ExecuteScalarAsync(ct);
    }

    // EnsureDatabase de DbUp necesita acceso a la base "mysql", que un usuario limitado a la suya no tiene.
    private void CrearBaseSiFalta()
    {
        var cadena = new MySqlConnectionStringBuilder(connectionString) { Pooling = false };
        try
        {
            using var existente = new MySqlConnection(cadena.ConnectionString);
            existente.Open();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.UnknownDatabase)
        {
            var nombre = cadena.Database.Replace("`", "``");
            cadena.Database = "";
            using var servidor = new MySqlConnection(cadena.ConnectionString);
            servidor.Open();
            using var orden = new MySqlCommand($"CREATE DATABASE IF NOT EXISTS `{nombre}`", servidor);
            orden.ExecuteNonQuery();
        }
    }

    /// <summary>Ejecuta la acción en una sola instancia a la vez, con un bloqueo del servidor MySQL.</summary>
    public async Task EnExclusivaAsync(Func<Task> accion, CancellationToken ct = default)
    {
        // Sin base de datos: puede que aún no exista. Sin pool: el bloqueo se libera al cerrar la conexión.
        var cadena = new MySqlConnectionStringBuilder(connectionString);
        var nombre = "sso:" + cadena.Database;
        cadena.Database = "";
        cadena.Pooling = false;
        await using var conexion = new MySqlConnection(cadena.ConnectionString);
        await conexion.OpenAsync(ct);
        await using var orden = new MySqlCommand("SELECT GET_LOCK(LEFT(@nombre, 64), 60)", conexion) { CommandTimeout = 70 };
        orden.Parameters.AddWithValue("@nombre", nombre);
        if (Convert.ToInt32(await orden.ExecuteScalarAsync(ct) is long y ? y : 0) != 1)
            throw new TimeoutException("Otra instancia mantiene bloqueada la inicialización de la base de datos.");
        await accion();
    }
}

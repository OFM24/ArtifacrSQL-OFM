using DbUp;
using MySqlConnector;

namespace Artifact.Sso.MySql.Migrations;

/// <summary>Crea la base de datos si falta y aplica, en orden, los scripts embebidos pendientes.</summary>
public class DataBaseInitializer(string connectionString)
{
    public IReadOnlyList<string> Aplicar()
    {
        EnsureDatabase.For.MySqlDatabase(connectionString);
        var resultado = DeployChanges.To
            .MySqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(DataBaseInitializer).Assembly, n => n.EndsWith(".sql", StringComparison.Ordinal))
            .LogToConsole()
            .Build()
            .PerformUpgrade();

        if (!resultado.Successful)
            throw new InvalidOperationException($"Falló el script '{resultado.ErrorScript?.Name}'.", resultado.Error);
        return resultado.Scripts.Select(s => s.Name).ToList();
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

using Artifact.Sso.MySql.Context;
using Artifact.Sso.MySql.Migrations;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Sso.Domain;
using Sso.Domain.Organizacion;
using Testcontainers.MySql;
using Xunit;

namespace Artifact.Sso.MySql.Tests;

/// <summary>
/// Base de datos vacía y única por clase de tests. Usa el servidor de SSO_TEST_MYSQL
/// (cadena sin base de datos) o, si no está definida, un contenedor de Docker.
/// </summary>
public class MySqlFixture : IAsyncLifetime
{
    private MySqlContainer? _contenedor;
    public string Cadena { get; private set; } = "";
    public IReadOnlyList<string> ScriptsAplicados { get; private set; } = [];

    public async Task InitializeAsync()
    {
        var servidor = Environment.GetEnvironmentVariable("SSO_TEST_MYSQL");
        if (string.IsNullOrEmpty(servidor))
        {
            _contenedor = new MySqlBuilder("mysql:8.0").WithUsername("root").Build();
            await _contenedor.StartAsync();
            servidor = _contenedor.GetConnectionString();
        }
        Cadena = new MySqlConnectionStringBuilder(servidor) { Database = "sso_test_" + Guid.NewGuid().ToString("N") }.ConnectionString;
        ScriptsAplicados = new DataBaseInitializer(Cadena).Aplicar();
    }

    public SsoDbContext CrearContexto() => CrearContexto(Cadena);

    public static SsoDbContext CrearContexto(string cadena) =>
        new(new DbContextOptionsBuilder<SsoDbContext>().UseMySql(cadena, new MySqlServerVersion("8.0.36")).UseOpenIddict().Options);

    /// <summary>Los tipos y roles de Catalogo ya están en la base de datos: solo se guarda lo demás.</summary>
    public async Task<T> GuardarAsync<T>(T entidad)
        where T : class
    {
        await using var db = CrearContexto();
        db.ChangeTracker.TrackGraph(entidad, nodo =>
            nodo.Entry.State =
                nodo.Entry.Entity is TipoObjeto or PadrePermitido or Rol or PermisoRegistrado or RolPermiso
                || Guardadas.Contains(nodo.Entry.Entity)
                    ? EntityState.Unchanged
                    : EntityState.Added
        );
        await db.SaveChangesAsync();
        foreach (var entrada in db.ChangeTracker.Entries())
            Guardadas.Add(entrada.Entity);
        return entidad;
    }

    private HashSet<object> Guardadas { get; } = new(ReferenceEqualityComparer.Instance);

    public async Task DisposeAsync()
    {
        await using (var db = CrearContexto())
            await db.Database.EnsureDeletedAsync();
        if (_contenedor is not null)
            await _contenedor.DisposeAsync();
    }
}

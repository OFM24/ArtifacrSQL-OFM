using Artifact.Sso.MySql.Context;
using Artifact.Sso.MySql.Migrations;
using Artifact.Sso.MySql.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MySqlConnector;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql;

public static class ServiceExtensions
{
    public const string ConnectionName = "SsoConnection";

    /// <summary>
    /// Registra contexto, repositorios, health check e inicializador. Lee la cadena
    /// <c>ConnectionStrings:SsoConnection</c> y, opcionalmente, <c>Sso:MySqlVersion</c>.
    /// </summary>
    public static IServiceCollection AddSsoMySql(this IServiceCollection services, IConfiguration cfg)
    {
        var cadena = cfg.GetConnectionString(ConnectionName);
        if (string.IsNullOrWhiteSpace(cadena))
            throw new InvalidOperationException($"Falta la cadena de conexión 'ConnectionStrings:{ConnectionName}'.");

        // Versión fija en lugar de AutoDetect: así el arranque no depende de que la BD responda.
        var version = new MySqlServerVersion(cfg["Sso:MySqlVersion"] ?? "8.0.36");
        services.AddDbContext<SsoDbContext>(o => o.UseMySql(cadena, version, m => m.EnableRetryOnFailure()).UseOpenIddict());

        // El driver no atiende a la cancelación mientras negocia la conexión: el límite va en la cadena.
        var cadenaSalud = new MySqlConnectionStringBuilder(cadena)
        {
            ConnectionTimeout = 3,
            DefaultCommandTimeout = 3,
            MaximumPoolSize = 2,
        }.ConnectionString;
        services.AddHealthChecks().AddAsyncCheck("sso-mysql", ct => ComprobarAsync(cadenaSalud, ct));
        services.AddScoped<IUnidadDeTrabajo, UnidadDeTrabajo>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IObjetoRepository, ObjetoRepository>();
        services.AddScoped<IEmpresaRepository, EmpresaRepository>();
        services.AddScoped<IAplicacionRepository, AplicacionRepository>();
        services.AddScoped<IAccesoRepository, AccesoRepository>();
        services.AddScoped<IProveedorSsoRepository, ProveedorSsoRepository>();
        services.AddScoped<ISeguridadRepository, SeguridadRepository>();
        services.AddScoped<ITokenRepository, TokenRepository>();
        services.AddScoped<IAuditoriaRepository, AuditoriaRepository>(); // La aplicación aporta ISelloAuditoria.
        services.AddScoped<IRolRepository, RolRepository>();
        services.AddScoped<IPasskeyRepository, PasskeyRepository>();
        services.AddScoped<IAvisoCierreRepository, AvisoCierreRepository>();
        services.AddSingleton(new DataBaseInitializer(cadena));
        return services;
    }

    // Sin los reintentos del contexto, que con la BD caída tardan más de un minuto: un balanceador necesita la respuesta en segundos.
    private static async Task<HealthCheckResult> ComprobarAsync(string cadena, CancellationToken ct)
    {
        try
        {
            await using var conexion = new MySqlConnection(cadena);
            await conexion.OpenAsync(ct);
            await using var orden = new MySqlCommand("SELECT 1", conexion);
            await orden.ExecuteScalarAsync(ct);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (ex is MySqlException or TimeoutException)
        {
            return HealthCheckResult.Unhealthy("MySQL no responde.", ex);
        }
    }
}

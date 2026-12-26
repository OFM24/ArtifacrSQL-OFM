using Artifact.Sso.MySql.Context;
using Artifact.Sso.MySql.Migrations;
using Artifact.Sso.MySql.Repositories;
using Artifact.Sso.MySql.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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
        services.AddDbContext<SsoDbContext>(o => o
            .UseMySql(cadena, version, m => m.EnableRetryOnFailure())
            .UseOpenIddict());

        services.AddHealthChecks().AddDbContextCheck<SsoDbContext>("sso-mysql");
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IObjetoRepository, ObjetoRepository>();
        services.AddScoped<ISeguridadRepository, SeguridadRepository>();
        services.AddSingleton<PasswordService>();
        services.AddSingleton(new DataBaseInitializer(cadena));
        return services;
    }
}

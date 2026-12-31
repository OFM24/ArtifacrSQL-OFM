namespace Sso.Domain.Puertos;

/// <summary>Sesiones, alertas y segundo factor.</summary>
public interface ISeguridadRepository
{
    void Agregar(SesionUsuario sesion);
    void Agregar(Alerta alerta);
    Task GuardarAsync(CancellationToken ct = default);

    /// <summary>Sesión no cerrada del usuario.</summary>
    Task<SesionUsuario?> ObtenerSesionAsync(Guid sesion, Guid usuario, CancellationToken ct = default);
    Task<IReadOnlyList<SesionUsuario>> SesionesActivasAsync(Guid usuario, DateTime ahoraUtc, CancellationToken ct = default);
    Task RegistrarUsoAsync(Guid sesion, DateTime ahoraUtc, DateTime expiraUtc, CancellationToken ct = default);
    Task MarcarMfaAsync(Guid sesion, CancellationToken ct = default);
    Task<bool> CerrarSesionAsync(Guid sesion, Guid usuario, DateTime ahoraUtc, CancellationToken ct = default);

    /// <summary>Cierra todas las sesiones del usuario, salvo la indicada.</summary>
    Task<int> CerrarSesionesAsync(Guid usuario, DateTime ahoraUtc, Guid? excepto = null, CancellationToken ct = default);

    /// <summary>Indica si el usuario tiene accesos anteriores y si alguno coincide en dispositivo o red.</summary>
    Task<(bool HayAnteriores, bool Conocido)> ComprobarOrigenAsync(
        Guid usuario,
        Guid? dispositivo,
        string? red,
        CancellationToken ct = default
    );

    Task<IReadOnlyList<Alerta>> UltimasAlertasAsync(Guid usuario, int cantidad, CancellationToken ct = default);

    /// <summary>Consume un paso TOTP. Devuelve false si ese paso, u otro posterior, ya se usó.</summary>
    Task<bool> ConsumirPasoTotpAsync(Guid usuario, long paso, CancellationToken ct = default);
    Task<bool> ConsumirCodigoRecuperacionAsync(Guid usuario, string hash, DateTime ahoraUtc, CancellationToken ct = default);

    /// <summary>Sustituye los códigos de recuperación. Los cambios se aplican al guardar.</summary>
    Task ReemplazarCodigosAsync(Guid usuario, IEnumerable<string> hashes, CancellationToken ct = default);
    Task<int> CodigosDisponiblesAsync(Guid usuario, CancellationToken ct = default);

    Task<int> BorrarSesionesAnterioresAsync(DateTime limiteUtc, CancellationToken ct = default);
}

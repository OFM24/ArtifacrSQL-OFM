namespace Sso.Domain.Puertos;

/// <summary>Avisos a las aplicaciones de que se ha cerrado una sesión. Los pendientes se deducen de las sesiones cerradas: sobreviven a un reinicio.</summary>
public interface IAvisoCierreRepository
{
    Task RegistrarParticipanteAsync(Guid sesion, string clienteId, CancellationToken ct = default);
    Task<IReadOnlyList<AvisoCierre>> PendientesAsync(int maximoIntentos, int cantidad, DateTime ahoraUtc, CancellationToken ct = default);

    /// <summary>Reserva el aviso para esta instancia hasta la fecha indicada. Devuelve false si otra se adelantó.</summary>
    Task<bool> ReservarAsync(AvisoCierre aviso, DateTime reintentarUtc, CancellationToken ct = default);
    Task CompletarAsync(AvisoCierre aviso, DateTime ahoraUtc, CancellationToken ct = default);
}

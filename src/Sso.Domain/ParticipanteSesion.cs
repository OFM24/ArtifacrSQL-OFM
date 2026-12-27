namespace Sso.Domain;

/// <summary>Aplicación que ha recibido tokens de una sesión y quiere saber cuándo se cierra.</summary>
/// <remarks>El repositorio registra los intentos con operaciones atómicas.</remarks>
public class ParticipanteSesion
{
    private ParticipanteSesion() { }

    public Guid SesionGuid { get; private set; }
    public string ClienteId { get; private set; } = null!;
    public int Intentos { get; private set; }
    public DateTime? ProximoIntento { get; private set; }
    public DateTime? AvisadoEn { get; private set; }
}

/// <summary>Aviso de cierre de sesión que falta por entregar a una aplicación.</summary>
public record AvisoCierre(Guid SesionGuid, Guid UsuarioGuid, string ClienteId, int Intentos);

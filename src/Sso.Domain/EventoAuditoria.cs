using System.Text.Json;

namespace Sso.Domain;

/// <summary>Hecho relevante para la seguridad. No se modifica ni se borra: cada uno se sella junto con el sello del anterior.</summary>
public class EventoAuditoria
{
    public const int DetalleMaximo = 500;
    private const int DispositivoMaximo = 255;

    private EventoAuditoria() { }

    public EventoAuditoria(
        TipoEvento tipo,
        Guid? usuarioGuid,
        DateTime fechaUtc,
        string? ip = null,
        string? dispositivo = null,
        string? detalle = null,
        ResultadoAcceso? resultado = null,
        Guid? actorGuid = null
    )
    {
        (Tipo, UsuarioGuid, Ip, Resultado, ActorGuid) = (tipo, usuarioGuid, ip, resultado, actorGuid);
        Fecha = new DateTime(fechaUtc.Ticks - fechaUtc.Ticks % TimeSpan.TicksPerMicrosecond, DateTimeKind.Utc); // La precisión de MySQL.
        Dispositivo = Recortar(dispositivo, DispositivoMaximo);
        Detalle = Recortar(detalle, DetalleMaximo);
    }

    /// <summary>Correlativo y sin huecos: así se nota si falta alguno.</summary>
    public long Id { get; private set; }
    public DateTime Fecha { get; private set; }
    public TipoEvento Tipo { get; private set; }

    /// <summary>Solo en los intentos de acceso.</summary>
    public ResultadoAcceso? Resultado { get; private set; }

    /// <summary>Cuenta afectada. Nulo si el identificador no corresponde a ningún usuario.</summary>
    public Guid? UsuarioGuid { get; private set; }

    /// <summary>Administrador que lo hizo, si no fue el propio usuario.</summary>
    public Guid? ActorGuid { get; private set; }
    public string? Ip { get; private set; }
    public string? Dispositivo { get; private set; }
    public string? Detalle { get; private set; }
    public string Sello { get; private set; } = "";

    /// <summary>Asigna su lugar en la cadena y calcula el sello.</summary>
    public void Sellar(long id, string selloAnterior, Func<string, string> sellar)
    {
        Id = id;
        Sello = sellar(Contenido(selloAnterior));
    }

    public bool EsAutentico(string selloAnterior, Func<string, string> sellar) => Sello == sellar(Contenido(selloAnterior));

    private string Contenido(string selloAnterior) =>
        JsonSerializer.Serialize(
            new object?[] { selloAnterior, Id, Fecha.Ticks, (int)Tipo, (int?)Resultado, UsuarioGuid, ActorGuid, Ip, Dispositivo, Detalle }
        );

    private static string? Recortar(string? texto, int maximo) => texto?.Length > maximo ? texto[..maximo] : texto;
}

public enum TipoEvento
{
    Acceso = 1,
    Registro = 2,
    PasswordCambiada = 3,
    MfaModificado = 4,
    PasskeyModificada = 5,
    SesionCerrada = 6,
    RefreshTokenReutilizado = 7,
    TokenCreado = 8,
    TokenRevocado = 9,
    ApiSecretRenovado = 10,
    ConsentimientoConcedido = 11,
    ConsentimientoRetirado = 12,
    AdministracionUsuario = 13,
    AdministracionAplicacion = 14,
    AdministracionEmpresa = 15,
}

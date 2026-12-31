namespace Sso.Domain;

public class Alerta
{
    public const int DetalleMaximo = 500;

    private Alerta() { }

    public Alerta(TipoAlerta tipo, Guid? usuarioGuid, string? ip, string detalle, DateTime fechaUtc)
    {
        (Tipo, UsuarioGuid, Ip, Fecha) = (tipo, usuarioGuid, ip, fechaUtc);
        Detalle = detalle.Length > DetalleMaximo ? detalle[..DetalleMaximo] : detalle;
    }

    public long Id { get; private set; }

    /// <summary>Nulo si afecta a todo el sistema.</summary>
    public Guid? UsuarioGuid { get; private set; }
    public TipoAlerta Tipo { get; private set; }
    public string? Ip { get; private set; }
    public string Detalle { get; private set; } = null!;
    public DateTime Fecha { get; private set; }
}

public enum TipoAlerta
{
    AccesoNuevo = 1,
    CuentaBloqueadaPorFallos = 2,
    AtaqueMasivo = 3,
    MfaModificado = 4,
    PasswordCambiada = 5,
    TokenCreado = 6,
    RefreshTokenReutilizado = 7,
    PasskeyModificada = 8,
}

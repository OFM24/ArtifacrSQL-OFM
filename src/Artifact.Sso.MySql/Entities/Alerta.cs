namespace Artifact.Sso.MySql.Entities;

public class Alerta
{
    public long Id { get; set; }

    /// <summary>Nulo si afecta a todo el sistema.</summary>
    public Guid? UsuarioGuid { get; set; }
    public TipoAlerta Tipo { get; set; }
    public string? Ip { get; set; }
    public required string Detalle { get; set; }
    public DateTime Fecha { get; set; }
}

public enum TipoAlerta
{
    AccesoNuevo = 1,
    CuentaBloqueadaPorFallos = 2,
    AtaqueMasivo = 3,
    MfaModificado = 4,
    PasswordCambiada = 5
}

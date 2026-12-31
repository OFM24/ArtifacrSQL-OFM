namespace Sso.Domain;

/// <summary>Acceso abierto por un usuario. Cerrarlo invalida su cookie y sus tokens.</summary>
/// <remarks>El uso y el cierre se registran en el repositorio con operaciones atómicas.</remarks>
public class SesionUsuario
{
    public static readonly TimeSpan VigenciaWeb = TimeSpan.FromHours(8);
    public static readonly TimeSpan VigenciaTokens = TimeSpan.FromDays(14);

    private SesionUsuario() { }

    public static SesionUsuario Abrir(Guid usuarioGuid, ContextoAcceso contexto, bool conMfa, DateTime ahoraUtc) =>
        new()
        {
            UsuarioGuid = usuarioGuid,
            Tipo = contexto.Tipo,
            Cliente = contexto.Cliente,
            DispositivoId = contexto.DispositivoId,
            Ip = contexto.Ip,
            Red = contexto.Red,
            UserAgent = contexto.UserAgent,
            Mfa = conMfa,
            FechaCreado = ahoraUtc,
            UltimoUso = ahoraUtc,
            Expira = ahoraUtc + (contexto.Tipo == TipoSesion.Web ? VigenciaWeb : VigenciaTokens),
        };

    public Guid Guid { get; private set; } = Guid.NewGuid();
    public Guid UsuarioGuid { get; private set; }
    public TipoSesion Tipo { get; private set; }

    public string? Cliente { get; private set; }
    public Guid? DispositivoId { get; private set; }
    public string? Ip { get; private set; }
    public string? Red { get; private set; }
    public string? UserAgent { get; private set; }

    /// <summary>El acceso se confirmó con un segundo factor.</summary>
    public bool Mfa { get; private set; }
    public DateTime FechaCreado { get; private set; }
    public DateTime UltimoUso { get; private set; }
    public DateTime Expira { get; private set; }
    public DateTime? CerradaEn { get; private set; }
}

public enum TipoSesion
{
    Web = 1,
    Aplicacion = 2,
}

namespace Artifact.Sso.MySql.Entities;

/// <summary>Acceso abierto por un usuario. Cerrarlo invalida su cookie y sus tokens.</summary>
public class SesionUsuario
{
    public Guid Guid { get; set; } = Guid.NewGuid();
    public Guid UsuarioGuid { get; set; }
    public TipoSesion Tipo { get; set; }

    /// <summary>ClientId de la aplicación que hizo el login, si no fue la web del SSO.</summary>
    public string? Cliente { get; set; }

    /// <summary>Identificador aleatorio guardado en una cookie del navegador.</summary>
    public Guid? DispositivoId { get; set; }
    public string? Ip { get; set; }

    /// <summary>Red de la IP (/24 en IPv4, /48 en IPv6), para reconocer accesos desde un sitio habitual.</summary>
    public string? Red { get; set; }
    public string? UserAgent { get; set; }

    /// <summary>El acceso se confirmó con un segundo factor.</summary>
    public bool Mfa { get; set; }
    public DateTime FechaCreado { get; set; }
    public DateTime UltimoUso { get; set; }
    public DateTime Expira { get; set; }
    public DateTime? CerradaEn { get; set; }
}

public enum TipoSesion
{
    Web = 1,
    Aplicacion = 2
}

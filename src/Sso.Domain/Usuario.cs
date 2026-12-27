using System.Security.Cryptography;

namespace Sso.Domain;

/// <summary>Cuenta del SSO. Su estado solo cambia con sus métodos; los contadores de fallos y códigos, en el repositorio de forma atómica.</summary>
public class Usuario : IFechable
{
    private Usuario() { }

    /// <summary>Cuenta nueva con su objeto. No puede acceder hasta que se llame a <see cref="EstablecerPassword"/>.</summary>
    public static Usuario Registrar(NombreUsuario nombreUsuario, Email email, string empresa, int rolId = Rol.UsuarioId)
    {
        var usuario = new Usuario { NombreUsuario = nombreUsuario, Email = email, RolId = rolId };
        usuario.Objeto = new Objeto(TipoObjeto.Usuario, empresa, "SSO");
        return usuario;
    }

    public Guid Guid { get; private set; } = Guid.NewGuid();
    public NombreUsuario NombreUsuario { get; private set; } = null!;
    public Email Email { get; private set; } = null!;

    /// <summary>Hash irreversible con sal; nunca la contraseña.</summary>
    public string PasswordHash { get; private set; } = "";
    public DateTime PasswordInicio { get; private set; }
    public DateTime PasswordFin { get; private set; }

    /// <summary>SHA-256 del API secret; el valor original solo se muestra al generarlo.</summary>
    public string? ApiSecretHash { get; private set; }
    public DateTime? ApiSecretExpira { get; private set; }

    /// <summary>Referencia a <see cref="Objeto.Id"/>.</summary>
    public int ObjectId { get; private set; }
    public Objeto Objeto { get; private set; } = null!;

    public int RolId { get; private set; } = Rol.UsuarioId;
    public Rol Rol { get; private set; } = null!;
    public bool EsAdministrador => RolId == Rol.AdminId;

    public DateTime? LastLogin { get; private set; }
    public bool Blocked { get; private set; }
    public bool Verificado { get; private set; }
    public int IntentosFallidos { get; private set; }
    public DateTime? BloqueadoHasta { get; private set; }

    /// <summary>Cambia para invalidar las sesiones y los refresh tokens emitidos.</summary>
    public Guid SecurityStamp { get; private set; } = Guid.NewGuid();

    /// <summary>Secreto TOTP cifrado por la aplicación.</summary>
    public string? TotpSecreto { get; private set; }

    /// <summary>Nulo mientras el usuario no confirme el primer código.</summary>
    public DateTime? TotpActivadoEn { get; private set; }

    /// <summary>Último paso TOTP aceptado: impide usar dos veces el mismo código.</summary>
    public long? TotpUltimoPaso { get; private set; }
    public bool MfaActivo => TotpActivadoEn is not null;

    public DateTime FechaCreado { get; private set; }
    public DateTime FechaModificado { get; private set; }

    /// <summary>Indica si el estado de la cuenta permite acceder. No comprueba la contraseña.</summary>
    /// <remarks>Requiere que <see cref="Objeto"/> esté cargado.</remarks>
    public ResultadoAcceso ComprobarAcceso(DateTime ahoraUtc)
    {
        if (Blocked) return ResultadoAcceso.Bloqueado;
        if (!Objeto.Enabled) return ResultadoAcceso.ObjetoDeshabilitado;
        if (!Verificado) return ResultadoAcceso.NoVerificado;
        if (ahoraUtc < PasswordInicio || ahoraUtc >= PasswordFin) return ResultadoAcceso.PasswordNoVigente;
        // El último: las sesiones abiertas lo toleran, y no debe ocultarles los motivos anteriores.
        if (BloqueadoHasta > ahoraUtc) return ResultadoAcceso.BloqueoTemporal;
        return ResultadoAcceso.Permitido;
    }

    /// <summary>
    /// Los tokens de larga duración no dependen de la vigencia de la contraseña, que suele ser menor, ni del bloqueo temporal,
    /// que cualquiera puede provocar fallando el login.
    /// </summary>
    /// <remarks>Requiere que <see cref="Objeto"/> esté cargado.</remarks>
    public bool PuedeUsarTokens => !Blocked && Verificado && Objeto.Enabled;

    public void EstablecerPassword(string hash, DateTime inicioUtc, TimeSpan vigencia)
    {
        ArgumentException.ThrowIfNullOrEmpty(hash);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(vigencia, TimeSpan.Zero);
        PasswordHash = hash;
        PasswordInicio = inicioUtc;
        PasswordFin = inicioUtc + vigencia;
        IntentosFallidos = 0;
        InvalidarSesiones();
    }

    /// <summary>Misma contraseña con un algoritmo o parámetros más fuertes: no afecta a su vigencia ni a las sesiones.</summary>
    public void RenovarHash(string hash)
    {
        ArgumentException.ThrowIfNullOrEmpty(hash);
        PasswordHash = hash;
    }

    /// <summary>Cambia el rol global. Las sesiones abiertas lo aplican en su siguiente petición.</summary>
    public void CambiarRol(int rolId) => RolId = rolId;

    /// <summary>Un administrador da por buena la cuenta.</summary>
    public void Verificar()
    {
        Verificado = true;
        Objeto.Validar();
    }

    public void Bloquear()
    {
        Blocked = true;
        InvalidarSesiones();
    }

    /// <summary>Quita tanto el bloqueo del administrador como el temporal por fallos.</summary>
    public void Desbloquear()
    {
        Blocked = false;
        OlvidarFallos();
    }

    /// <summary>Acceso completado con todos sus factores.</summary>
    /// <remarks>No debe llamarse al acertar solo la contraseña: al olvidar los fallos, permitiría probar códigos MFA sin límite.</remarks>
    public void RegistrarAcceso(DateTime ahoraUtc)
    {
        LastLogin = ahoraUtc;
        OlvidarFallos();
    }

    /// <summary>Guarda un secreto TOTP, ya cifrado, a la espera de que el usuario confirme un código.</summary>
    public void PrepararMfa(string secretoCifrado)
    {
        if (MfaActivo) throw new InvalidOperationException("El usuario ya tiene MFA activo.");
        ArgumentException.ThrowIfNullOrEmpty(secretoCifrado);
        TotpSecreto = secretoCifrado;
    }

    public void ActivarMfa(DateTime ahoraUtc)
    {
        if (MfaActivo || TotpSecreto is null) throw new InvalidOperationException("No hay un segundo factor pendiente de activar.");
        TotpActivadoEn = ahoraUtc;
    }

    public void DesactivarMfa()
    {
        TotpSecreto = null;
        TotpActivadoEn = null;
    }

    /// <summary>Para quien pierde el móvil y los códigos: quita el segundo factor y cierra sus sesiones.</summary>
    public void RestablecerMfa()
    {
        DesactivarMfa();
        InvalidarSesiones();
    }

    /// <summary>Asigna un API secret nuevo y devuelve su valor, que no se podrá recuperar después.</summary>
    public string RotarApiSecret(DateTime expiraUtc)
    {
        var secreto = Secretos.NuevoApiSecret();
        ApiSecretHash = Secretos.Hash(secreto);
        ApiSecretExpira = expiraUtc;
        return secreto;
    }

    public void InvalidarSesiones() => SecurityStamp = Guid.NewGuid();

    /// <summary>Resumen del sello: puede viajar en un token sin cifrar sin exponerlo.</summary>
    public static string Huella(Guid sello) => Convert.ToHexStringLower(SHA256.HashData(sello.ToByteArray()))[..32];

    private void OlvidarFallos()
    {
        IntentosFallidos = 0;
        BloqueadoHasta = null;
    }
}

public enum ResultadoAcceso
{
    Permitido = 0,
    CredencialesInvalidas = 1,
    Bloqueado = 2,
    BloqueoTemporal = 3,
    NoVerificado = 4,
    PasswordNoVigente = 5,
    ObjetoDeshabilitado = 6,
    MfaRequerido = 7,
    MfaInvalido = 8,

    /// <summary>El rol exige un segundo factor y el usuario aún no lo ha configurado.</summary>
    MfaPorActivar = 9
}

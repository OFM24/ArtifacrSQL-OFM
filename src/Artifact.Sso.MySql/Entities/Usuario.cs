namespace Artifact.Sso.MySql.Entities;

public class Usuario : IFechable
{
    public Guid Guid { get; set; } = Guid.NewGuid();
    public required string NombreUsuario { get; set; }
    public required string Email { get; set; }

    /// <summary>Hash irreversible con sal; nunca la contraseña.</summary>
    public string PasswordHash { get; set; } = "";
    public DateTime PasswordInicio { get; set; }
    public DateTime PasswordFin { get; set; }

    /// <summary>SHA-256 del API secret; el valor original solo se muestra al generarlo.</summary>
    public string? ApiSecretHash { get; set; }
    public DateTime? ApiSecretExpira { get; set; }

    /// <summary>Referencia a <see cref="Objeto.Id"/>.</summary>
    public int ObjectId { get; set; }
    public Objeto Objeto { get; set; } = null!;

    public int RolId { get; set; } = Rol.UsuarioId;
    public Rol Rol { get; set; } = null!;

    public DateTime? LastLogin { get; set; }
    public bool Blocked { get; set; }
    public bool Verificado { get; set; }
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHasta { get; set; }

    /// <summary>Cambia para invalidar las sesiones y los refresh tokens emitidos.</summary>
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();

    /// <summary>Secreto TOTP cifrado por la aplicación.</summary>
    public string? TotpSecreto { get; set; }

    /// <summary>Nulo mientras el usuario no confirme el primer código.</summary>
    public DateTime? TotpActivadoEn { get; set; }

    /// <summary>Último paso TOTP aceptado: impide usar dos veces el mismo código.</summary>
    public long? TotpUltimoPaso { get; set; }
    public bool MfaActivo => TotpActivadoEn is not null;

    public DateTime FechaCreado { get; set; }
    public DateTime FechaModificado { get; set; }

    /// <summary>Indica si el estado de la cuenta permite acceder. No comprueba la contraseña.</summary>
    /// <remarks>Requiere que <see cref="Objeto"/> esté cargado.</remarks>
    public ResultadoAcceso ComprobarAcceso(DateTime ahoraUtc)
    {
        if (Blocked) return ResultadoAcceso.Bloqueado;
        if (BloqueadoHasta > ahoraUtc) return ResultadoAcceso.BloqueoTemporal;
        if (!Objeto.Enabled) return ResultadoAcceso.ObjetoDeshabilitado;
        if (!Verificado) return ResultadoAcceso.NoVerificado;
        if (ahoraUtc < PasswordInicio || ahoraUtc >= PasswordFin) return ResultadoAcceso.PasswordNoVigente;
        return ResultadoAcceso.Permitido;
    }

    public void EstablecerPassword(string hash, DateTime inicioUtc, TimeSpan vigencia)
    {
        ArgumentException.ThrowIfNullOrEmpty(hash);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(vigencia, TimeSpan.Zero);
        PasswordHash = hash;
        PasswordInicio = inicioUtc;
        PasswordFin = inicioUtc + vigencia;
        InvalidarSesiones();
    }

    public void InvalidarSesiones() => SecurityStamp = Guid.NewGuid();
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

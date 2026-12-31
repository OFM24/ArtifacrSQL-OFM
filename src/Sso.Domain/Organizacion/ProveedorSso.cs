namespace Sso.Domain.Organizacion;

/// <summary>Un SSO: este u otro externo. Si cuelga de una empresa, solo vale para ella y su rama.</summary>
public class ProveedorSso
{
    public const int IssuerMaximo = 255;
    public const int ClientIdMaximo = 255;

    private ProveedorSso() { }

    /// <param name="tipo">El tipo <see cref="TiposObjeto.ProveedorSso"/>.</param>
    /// <param name="clientId">Con el que este sistema está registrado en él. Nulo en el propio.</param>
    /// <param name="empresa">Nulo para que valga para todos.</param>
    public ProveedorSso(TipoObjeto tipo, string nombre, string issuer, string? clientId, Objeto? empresa = null)
    {
        if (
            !Uri.TryCreate(issuer, UriKind.Absolute, out var uri)
            || issuer.Length > IssuerMaximo
            || uri.Query.Length > 0
            || uri.Fragment.Length > 0
            || !(uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
        )
            throw new DominioException("El issuer debe ser una URL https sin parámetros.");
        if (clientId?.Length > ClientIdMaximo)
            throw new DominioException($"El client_id admite hasta {ClientIdMaximo} caracteres.");
        Objeto = new Objeto(tipo, nombre, empresa);
        (ObjetoGuid, Issuer, ClientId) = (Objeto.Guid, issuer, clientId);
    }

    public Guid Guid { get; private set; } = Guid.CreateVersion7();
    public Guid ObjetoGuid { get; private set; }
    public Objeto Objeto { get; private set; } = null!;

    /// <summary>Tal como llega en el claim "iss": se compara carácter a carácter.</summary>
    public string Issuer { get; private set; } = null!;
    public string? ClientId { get; private set; }

    public bool AtiendeA(Objeto objeto) => Objeto.EstaActivo && (Objeto.PadreGuid is not { } empresa || objeto.EstaEn(empresa));
}

/// <summary>Quién es un objeto dentro de un SSO. Se reconoce por emisor y "sub", nunca por email: otro SSO podría declarar el de cualquiera.</summary>
public class IdentidadSso
{
    /// <summary>El máximo que admite OpenID Connect.</summary>
    public const int SubjectMaximo = 255;

    private IdentidadSso() { }

    public IdentidadSso(Objeto objeto, ProveedorSso proveedor, string subject, DateTime ahoraUtc)
    {
        if (subject.Length is 0 or > SubjectMaximo)
            throw new DominioException($"El sub es obligatorio (máximo {SubjectMaximo} caracteres).");
        if (!proveedor.AtiendeA(objeto))
            throw new DominioException($"'{proveedor.Objeto.Nombre}' no está disponible para '{objeto.Nombre}'.");
        (Objeto, ObjetoGuid, Proveedor, ProveedorGuid, Subject, FechaVinculo) = (
            objeto,
            objeto.Guid,
            proveedor,
            proveedor.Guid,
            subject,
            ahoraUtc
        );
    }

    public Guid Guid { get; private set; } = Guid.CreateVersion7();
    public Guid ObjetoGuid { get; private set; }
    public Objeto Objeto { get; private set; } = null!;
    public Guid ProveedorGuid { get; private set; }
    public ProveedorSso Proveedor { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public DateTime FechaVinculo { get; private set; }
    public DateTime? UltimoUso { get; private set; }

    /// <summary>Se comprueba en cada uso: el SSO o el objeto pueden haberse deshabilitado o cambiado de empresa.</summary>
    public bool EsValida => Objeto.EstaActivo && Proveedor.AtiendeA(Objeto);

    public void RegistrarUso(DateTime ahoraUtc) => UltimoUso = ahoraUtc;
}

/// <summary>Token emitido por otro SSO. Solo se conserva su hash. Los de este SSO tienen sus propias tablas.</summary>
public class TokenSso
{
    private TokenSso() { }

    public TokenSso(IdentidadSso identidad, TipoTokenSso tipo, string valor, DateTime emitidoUtc, DateTime expiraUtc)
    {
        ArgumentException.ThrowIfNullOrEmpty(valor);
        Vigencia.Comprobar(emitidoUtc, expiraUtc);
        (Identidad, IdentidadGuid, Tipo, Hash, Emitido, Expira) = (
            identidad,
            identidad.Guid,
            tipo,
            Secretos.Hash(valor),
            emitidoUtc,
            expiraUtc
        );
    }

    public Guid Guid { get; private set; } = Guid.CreateVersion7();
    public Guid IdentidadGuid { get; private set; }
    public IdentidadSso Identidad { get; private set; } = null!;
    public TipoTokenSso Tipo { get; private set; }
    public string Hash { get; private set; } = null!;
    public DateTime Emitido { get; private set; }
    public DateTime Expira { get; private set; }
    public DateTime? RevocadoEn { get; private set; }

    public bool EsValido(DateTime ahoraUtc) => RevocadoEn is null && Vigencia.Incluye(Emitido, Expira, ahoraUtc) && Identidad.EsValida;

    public void Revocar(DateTime ahoraUtc) => RevocadoEn ??= ahoraUtc;
}

public enum TipoTokenSso
{
    Acceso = 1,
    Refresco = 2,
    Identidad = 3,
}

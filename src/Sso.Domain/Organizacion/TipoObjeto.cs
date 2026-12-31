namespace Sso.Domain.Organizacion;

/// <summary>Clase de objeto y de qué tipos puede colgar. Es una tabla, y no un enum, para que otros proyectos añadan los suyos.</summary>
public class TipoObjeto
{
    private readonly List<PadrePermitido> _padres = [];

    private TipoObjeto() { }

    /// <param name="padres">Tipos de los que puede colgar.</param>
    public TipoObjeto(Guid guid, string codigo, string nombre, bool puedeSerRaiz, params IEnumerable<Guid> padres)
    {
        (Guid, Codigo, Nombre, PuedeSerRaiz) = (guid, codigo, nombre, puedeSerRaiz);
        _padres.AddRange(padres.Select(p => new PadrePermitido(guid, p)));
    }

    public Guid Guid { get; private set; }
    public string Codigo { get; private set; } = null!;
    public string Nombre { get; private set; } = null!;
    public bool PuedeSerRaiz { get; private set; }
    public IReadOnlyCollection<PadrePermitido> Padres => _padres;

    public bool AdmitePadre(Guid tipo) => _padres.Any(p => p.PadreGuid == tipo);
}

public class PadrePermitido
{
    private PadrePermitido() { }

    internal PadrePermitido(Guid tipoGuid, Guid padreGuid) => (TipoGuid, PadreGuid) = (tipoGuid, padreGuid);

    public Guid TipoGuid { get; private set; }
    public Guid PadreGuid { get; private set; }
}

/// <summary>Tipos que crea el script 009.</summary>
public static class TiposObjeto
{
    public static readonly Guid Empresa = new("0a000000-0000-4000-8000-000000000001");
    public static readonly Guid Unidad = new("0a000000-0000-4000-8000-000000000002");
    public static readonly Guid Usuario = new("0a000000-0000-4000-8000-000000000003");
    public static readonly Guid Recurso = new("0a000000-0000-4000-8000-000000000004");
    public static readonly Guid ProveedorSso = new("0a000000-0000-4000-8000-000000000005");
}

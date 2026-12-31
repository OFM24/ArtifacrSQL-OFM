namespace Sso.Domain.Organizacion;

/// <summary>Nodo del árbol de CORE: empresa, unidad, usuario, recurso o SSO. Lo específico de cada tipo va en su propia entidad.</summary>
/// <remarks>Las reglas que miran hacia arriba necesitan los ascendientes cargados: los repositorios los traen con el objeto.</remarks>
public class Objeto : IFechable
{
    public const int NombreMaximo = 150;
    public const int SistemaMaximo = 100;
    public const string SistemaPropio = "SSO";

    private Objeto() { }

    /// <param name="sistema">Sistema que lo registra.</param>
    /// <exception cref="DominioException">Los datos no son válidos o el tipo no puede colgar de ese padre.</exception>
    public Objeto(TipoObjeto tipo, string nombre, Objeto? padre = null, string sistema = SistemaPropio, Guid? ownerGuid = null)
    {
        (Tipo, TipoGuid, OwnerGuid) = (tipo, tipo.Guid, ownerGuid);
        Sistema = Texto.Obligatorio(sistema, SistemaMaximo, "El sistema");
        Nombre = Texto.Obligatorio(nombre, NombreMaximo, "El nombre");
        MoverA(padre);
    }

    /// <summary>Versión 7: ordenado por fecha, para no fragmentar los índices.</summary>
    public Guid Guid { get; private set; } = Guid.CreateVersion7();
    public Guid TipoGuid { get; private set; }
    public TipoObjeto Tipo { get; private set; } = null!;
    public Guid? PadreGuid { get; private set; }
    public Objeto? Padre { get; private set; }

    /// <summary>Usuario que responde del objeto. No le da permisos.</summary>
    public Guid? OwnerGuid { get; private set; }
    public Usuario? Owner { get; private set; }

    public string Nombre { get; private set; } = null!;
    public string Sistema { get; private set; } = null!;
    public bool Enabled { get; private set; } = true;
    public bool Validated { get; private set; }
    public DateTime FechaCreado { get; private set; }
    public DateTime FechaModificado { get; private set; }

    /// <summary>Está habilitado, y también todo aquello de lo que cuelga.</summary>
    public bool EstaActivo => Linaje().All(o => o.Enabled);

    /// <summary>La empresa a la que pertenece: ella misma o la más cercana subiendo por el árbol.</summary>
    public Objeto? EmpresaMasCercana => Linaje().FirstOrDefault(o => o.TipoGuid == TiposObjeto.Empresa);

    /// <summary>Es ese objeto o cuelga de él, a cualquier nivel.</summary>
    public bool EstaEn(Guid raiz) => Linaje().Any(o => o.Guid == raiz);

    /// <summary>Lo cuelga de otro objeto, junto con toda su rama. Requiere <see cref="Tipo"/>.</summary>
    public void MoverA(Objeto? padre)
    {
        if (padre is null ? !Tipo.PuedeSerRaiz : !Tipo.AdmitePadre(padre.TipoGuid))
            throw new DominioException(
                padre is null
                    ? $"'{Nombre}' debe colgar de otro objeto."
                    : $"'{Nombre}' no puede colgar de '{padre.Nombre}': su tipo no lo permite."
            );
        if (padre?.EstaEn(Guid) == true)
            throw new DominioException("Un objeto no puede colgar de sí mismo ni de algo que cuelga de él.");
        (Padre, PadreGuid) = (padre, padre?.Guid);
    }

    public void Renombrar(string nombre) => Nombre = Texto.Obligatorio(nombre, NombreMaximo, "El nombre");

    public void Validar() => Validated = true;

    public void Habilitar() => Enabled = true;

    /// <summary>Deja sin efecto toda su rama, sin modificar cada hijo.</summary>
    public void Deshabilitar() => Enabled = false;

    /// <summary>El objeto y sus ascendientes, de abajo arriba.</summary>
    private IEnumerable<Objeto> Linaje()
    {
        for (var actual = this; actual is not null; actual = actual.Padre)
        {
            yield return actual;
            // Seguir como si fuera una raíz daría por activa una rama deshabilitada.
            if (actual is { PadreGuid: not null, Padre: null })
                throw new InvalidOperationException("Faltan por cargar los ascendientes del objeto.");
        }
    }
}

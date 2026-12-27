namespace Sso.Domain;

/// <summary>Elemento registrado en el sistema. Cada usuario tiene uno asociado.</summary>
public class Objeto : IFechable
{
    public const int EmpresaMaximo = 150;
    public const int SistemaMaximo = 100;

    private Objeto() { }

    public Objeto(TipoObjeto tipo, string empresa, string sistema, Guid? ownerGuid = null)
    {
        (Tipo, Empresa, Sistema, OwnerGuid) = (tipo, empresa.Trim(), sistema.Trim(), ownerGuid);
        if (Empresa.Length is 0 or > EmpresaMaximo) throw new DominioException($"La empresa es obligatoria (máximo {EmpresaMaximo} caracteres).");
        if (Sistema.Length is 0 or > SistemaMaximo) throw new DominioException($"El sistema es obligatorio (máximo {SistemaMaximo} caracteres).");
    }

    /// <summary>Clave primaria autoincremental.</summary>
    public int Id { get; private set; }

    /// <summary>Clave alternativa: única, obligatoria e independiente de <see cref="Id"/>.</summary>
    public Guid Guid { get; private set; } = Guid.NewGuid();

    public TipoObjeto Tipo { get; private set; }
    public string Empresa { get; private set; } = null!;
    public string Sistema { get; private set; } = null!;
    public bool Enabled { get; private set; } = true;
    public bool Validated { get; private set; }
    public DateTime FechaCreado { get; private set; }
    public DateTime FechaModificado { get; private set; }

    /// <summary>Usuario propietario. Es opcional: el objeto se crea antes que su usuario.</summary>
    public Guid? OwnerGuid { get; private set; }
    public Usuario? Owner { get; private set; }

    public void Validar() => Validated = true;
    public void Habilitar() => Enabled = true;

    /// <summary>Un usuario con su objeto deshabilitado no puede acceder.</summary>
    public void Deshabilitar() => Enabled = false;
}

public enum TipoObjeto
{
    Usuario = 1,
    Aplicacion = 2,
    Recurso = 3
}

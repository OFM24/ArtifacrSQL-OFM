namespace Artifact.Sso.MySql.Entities;

/// <summary>Elemento registrado en el sistema. Cada usuario tiene uno asociado.</summary>
public class Objeto : IFechable
{
    /// <summary>Clave primaria autoincremental.</summary>
    public int Id { get; set; }

    /// <summary>Clave alternativa: única, obligatoria e independiente de <see cref="Id"/>.</summary>
    public Guid Guid { get; set; } = Guid.NewGuid();

    public TipoObjeto Tipo { get; set; }
    public required string Empresa { get; set; }
    public required string Sistema { get; set; }
    public bool Enabled { get; set; } = true;
    public bool Validated { get; set; }
    public DateTime FechaCreado { get; set; }
    public DateTime FechaModificado { get; set; }

    /// <summary>Usuario propietario. Es opcional: el objeto se crea antes que su usuario.</summary>
    public Guid? OwnerGuid { get; set; }
    public Usuario? Owner { get; set; }
}

public enum TipoObjeto
{
    Usuario = 1,
    Aplicacion = 2,
    Recurso = 3
}

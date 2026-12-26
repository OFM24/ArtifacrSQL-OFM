namespace Artifact.Sso.MySql.Entities;

/// <summary>Entidad cuyas fechas (UTC) mantiene <see cref="Context.SsoDbContext"/> al guardar.</summary>
public interface IFechable
{
    DateTime FechaCreado { get; set; }
    DateTime FechaModificado { get; set; }
}

namespace Sso.Domain;

/// <summary>Entidad cuyas fechas (UTC) mantiene el adaptador de persistencia al guardar.</summary>
public interface IFechable
{
    DateTime FechaCreado { get; }
    DateTime FechaModificado { get; }
}

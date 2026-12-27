using Sso.Domain.Organizacion;

namespace Sso.Domain.Puertos;

public interface IAccesoRepository
{
    /// <summary>También los caducados, con su objeto sin ascendientes y su rol con los permisos.</summary>
    Task<IReadOnlyList<Acceso>> DeUsuarioAsync(Guid usuario, CancellationToken ct = default);
    void Agregar(Acceso acceso);
    void Borrar(Acceso acceso);
}

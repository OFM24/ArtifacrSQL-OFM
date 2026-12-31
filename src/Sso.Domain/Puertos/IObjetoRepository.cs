using Sso.Domain.Organizacion;

namespace Sso.Domain.Puertos;

public interface IObjetoRepository
{
    /// <summary>Con su tipo y todos sus ascendientes.</summary>
    Task<Objeto?> ObtenerAsync(Guid guid, CancellationToken ct = default);
    Task<TipoObjeto> TipoAsync(Guid guid, CancellationToken ct = default);

    /// <summary>
    /// Hasta liberarlo, nadie más puede mover ramas: dos movimientos simultáneos podrían cerrar un ciclo.
    /// Descarta lo leído antes, que podría estar anticuado.
    /// </summary>
    Task<IAsyncDisposable> BloquearArbolAsync(CancellationToken ct = default);
}

namespace Sso.Domain.Puertos;

public interface IObjetoRepository
{
    Task<Objeto?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<Objeto?> ObtenerAsync(Guid guid, CancellationToken ct = default);
    Task<IReadOnlyList<Objeto>> ListarPorEmpresaAsync(string empresa, CancellationToken ct = default);
    void Agregar(Objeto objeto);
    Task GuardarAsync(CancellationToken ct = default);
}

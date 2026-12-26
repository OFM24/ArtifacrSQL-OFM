using Artifact.Sso.MySql.Context;
using Artifact.Sso.MySql.Entities;
using Microsoft.EntityFrameworkCore;

namespace Artifact.Sso.MySql.Repositories;

public interface IObjetoRepository
{
    Task<Objeto?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<Objeto?> ObtenerAsync(Guid guid, CancellationToken ct = default);
    Task<IReadOnlyList<Objeto>> ListarPorEmpresaAsync(string empresa, CancellationToken ct = default);
    void Agregar(Objeto objeto);
    Task GuardarAsync(CancellationToken ct = default);
}

public class ObjetoRepository(SsoDbContext db) : IObjetoRepository
{
    public Task<Objeto?> ObtenerAsync(int id, CancellationToken ct = default) =>
        db.Objetos.SingleOrDefaultAsync(o => o.Id == id, ct);

    public Task<Objeto?> ObtenerAsync(Guid guid, CancellationToken ct = default) =>
        db.Objetos.SingleOrDefaultAsync(o => o.Guid == guid, ct);

    public async Task<IReadOnlyList<Objeto>> ListarPorEmpresaAsync(string empresa, CancellationToken ct = default) =>
        await db.Objetos.Where(o => o.Empresa == empresa).OrderBy(o => o.Id).ToListAsync(ct);

    public void Agregar(Objeto objeto) => db.Objetos.Add(objeto);

    public Task GuardarAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}

using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using Sso.Domain.Organizacion;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class AccesoRepository(SsoDbContext db) : IAccesoRepository
{
    public async Task<IReadOnlyList<Acceso>> DeUsuarioAsync(Guid usuario, CancellationToken ct = default) =>
        await db
            .Accesos.Where(a => a.UsuarioGuid == usuario)
            .Include(a => a.Objeto)
            .Include(a => a.Rol.Permisos)
            .OrderBy(a => a.Desde)
            .AsSplitQuery()
            .ToListAsync(ct);

    public void Agregar(Acceso acceso) => db.Accesos.Add(acceso);

    public void Borrar(Acceso acceso) => db.Accesos.Remove(acceso);
}

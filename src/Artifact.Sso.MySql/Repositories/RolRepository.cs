using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Sso.Domain;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class RolRepository(SsoDbContext db) : IRolRepository
{
    public async Task<IReadOnlyList<RolAplicacion>> ListarAsync(string? clienteId = null, CancellationToken ct = default) =>
        await db
            .RolesAplicacion.AsNoTracking()
            .Where(r => clienteId == null || r.ClienteId == clienteId)
            .OrderBy(r => r.ClienteId)
            .ThenBy(r => r.Nombre)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<RolAplicacion>> DeUsuarioAsync(
        Guid usuario,
        string? clienteId = null,
        CancellationToken ct = default
    ) =>
        await db
            .RolesAplicacion.AsNoTracking()
            .Where(r =>
                (clienteId == null || r.ClienteId == clienteId)
                && db.AsignacionesRol.Any(a => a.UsuarioGuid == usuario && a.RolGuid == r.Guid)
            )
            .OrderBy(r => r.ClienteId)
            .ThenBy(r => r.Nombre)
            .ToListAsync(ct);

    public async Task<bool> CrearAsync(RolAplicacion rol, CancellationToken ct = default)
    {
        db.Add(rol);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry or MySqlErrorCode.NoReferencedRow2 })
        {
            db.Entry(rol).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> BorrarAsync(Guid rol, CancellationToken ct = default) =>
        await db.RolesAplicacion.Where(r => r.Guid == rol).ExecuteDeleteAsync(ct) == 1;

    public async Task EstablecerAsync(Guid usuario, IReadOnlyCollection<Guid> roles, CancellationToken ct = default)
    {
        var actuales = await db.AsignacionesRol.Where(a => a.UsuarioGuid == usuario).ToListAsync(ct);
        db.RemoveRange(actuales.Where(a => !roles.Contains(a.RolGuid)));
        db.AddRange(roles.Except(actuales.Select(a => a.RolGuid)).Select(r => new AsignacionRol(usuario, r)));
        await db.SaveChangesAsync(ct);
    }
}

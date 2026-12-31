using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using Sso.Domain.Organizacion;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class AplicacionRepository(SsoDbContext db) : IAplicacionRepository
{
    public async Task<IReadOnlyList<Aplicacion>> ListarAsync(CancellationToken ct = default) =>
        await db.Aplicaciones.AsNoTracking().OrderBy(a => a.Nombre).ToListAsync(ct);

    public Task<Aplicacion?> BuscarAsync(string clientId, CancellationToken ct = default) =>
        db.Aplicaciones.SingleOrDefaultAsync(a => a.ClientId == clientId, ct);

    public async Task RegistrarAsync(string clientId, string nombre, CancellationToken ct = default)
    {
        if (await BuscarAsync(clientId, ct) is { } existente)
            existente.Renombrar(nombre);
        else
            db.Aplicaciones.Add(new Aplicacion(nombre, clientId));
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Aplicacion>> DisponiblesAsync(Guid empresa, DateTime ahoraUtc, CancellationToken ct = default) =>
        await Disponibles(empresa, ahoraUtc).AsNoTracking().OrderBy(a => a.Nombre).ToListAsync(ct);

    public Task<bool> EstaDisponibleAsync(Guid empresa, string clientId, DateTime ahoraUtc, CancellationToken ct = default) =>
        Disponibles(empresa, ahoraUtc).AnyAsync(a => a.ClientId == clientId, ct);

    public async Task<IReadOnlyList<EmpresaAplicacion>> AsignacionesAsync(Guid empresa, CancellationToken ct = default) =>
        await db.EmpresasAplicaciones.Where(a => a.EmpresaGuid == empresa).ToListAsync(ct);

    public void Asignar(EmpresaAplicacion asignacion) => db.EmpresasAplicaciones.Add(asignacion);

    public void Retirar(EmpresaAplicacion asignacion) => db.EmpresasAplicaciones.Remove(asignacion);

    private IQueryable<Aplicacion> Disponibles(Guid empresa, DateTime ahora) =>
        db.Aplicaciones.Where(a =>
            a.Enabled
            && db.EmpresasAplicaciones.Any(e =>
                e.EmpresaGuid == empresa && e.AplicacionGuid == a.Guid && e.Desde <= ahora && (e.Hasta == null || e.Hasta > ahora)
            )
        );
}

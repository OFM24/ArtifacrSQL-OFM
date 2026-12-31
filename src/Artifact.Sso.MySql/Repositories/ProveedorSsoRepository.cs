using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using Sso.Domain.Organizacion;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class ProveedorSsoRepository(SsoDbContext db) : IProveedorSsoRepository
{
    private IQueryable<IdentidadSso> Identidades => db.IdentidadesSso.Include(i => i.Objeto).Include(i => i.Proveedor.Objeto);

    public async Task<ProveedorSso?> BuscarAsync(string issuer, CancellationToken ct = default)
    {
        var proveedor = await db.ProveedoresSso.Include(p => p.Objeto).SingleOrDefaultAsync(p => p.Issuer == issuer, ct);
        await db.CargarLinajeAsync(proveedor?.Objeto, ct);
        return proveedor;
    }

    public async Task<IdentidadSso?> BuscarIdentidadAsync(string issuer, string subject, CancellationToken ct = default) =>
        await CompletarAsync(await Identidades.SingleOrDefaultAsync(i => i.Proveedor.Issuer == issuer && i.Subject == subject, ct), ct);

    public async Task<IReadOnlyList<IdentidadSso>> IdentidadesAsync(Guid objeto, CancellationToken ct = default)
    {
        var identidades = await Identidades.Where(i => i.ObjetoGuid == objeto).OrderBy(i => i.FechaVinculo).ToListAsync(ct);
        foreach (var identidad in identidades)
            await CompletarAsync(identidad, ct);
        return identidades;
    }

    public async Task<TokenSso?> BuscarTokenAsync(string hash, CancellationToken ct = default)
    {
        var token = await db
            .TokensSso.Include(t => t.Identidad.Objeto)
            .Include(t => t.Identidad.Proveedor.Objeto)
            .SingleOrDefaultAsync(t => t.Hash == hash, ct);
        await CompletarAsync(token?.Identidad, ct);
        return token;
    }

    public void Agregar(ProveedorSso proveedor) => db.ProveedoresSso.Add(proveedor);

    public void Agregar(IdentidadSso identidad) => db.IdentidadesSso.Add(identidad);

    public void Agregar(TokenSso token) => db.TokensSso.Add(token);

    public Task GuardarAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    private async Task<IdentidadSso?> CompletarAsync(IdentidadSso? identidad, CancellationToken ct)
    {
        await db.CargarLinajeAsync(identidad?.Objeto, ct);
        await db.CargarLinajeAsync(identidad?.Proveedor.Objeto, ct);
        return identidad;
    }
}

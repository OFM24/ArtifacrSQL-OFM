using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using Sso.Domain;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class SeguridadRepository(SsoDbContext db) : ISeguridadRepository
{
    public void Agregar(SesionUsuario sesion) => db.Sesiones.Add(sesion);

    public void Agregar(Alerta alerta) => db.Alertas.Add(alerta);

    public Task GuardarAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public Task<SesionUsuario?> ObtenerSesionAsync(Guid sesion, Guid usuario, CancellationToken ct = default) =>
        db.Sesiones.AsNoTracking().SingleOrDefaultAsync(s => s.Guid == sesion && s.UsuarioGuid == usuario && s.CerradaEn == null, ct);

    public async Task<IReadOnlyList<SesionUsuario>> SesionesActivasAsync(Guid usuario, DateTime ahoraUtc, CancellationToken ct = default)
    {
        return await db
            .Sesiones.AsNoTracking()
            .Where(s => s.UsuarioGuid == usuario && s.CerradaEn == null && s.Expira > ahoraUtc)
            .OrderByDescending(s => s.UltimoUso)
            .ToListAsync(ct);
    }

    public async Task RegistrarUsoAsync(Guid sesion, DateTime ahoraUtc, DateTime expiraUtc, CancellationToken ct = default)
    {
        await db.Sesiones.Where(s => s.Guid == sesion).ExecuteUpdateAsync(s => s.SetProperty(x => x.UltimoUso, ahoraUtc), ct);
        await db
            .Sesiones.Where(s => s.Guid == sesion && s.Expira < expiraUtc)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Expira, expiraUtc), ct);
    }

    public Task MarcarMfaAsync(Guid sesion, CancellationToken ct = default) =>
        db.Sesiones.Where(s => s.Guid == sesion).ExecuteUpdateAsync(s => s.SetProperty(x => x.Mfa, true), ct);

    public async Task<bool> CerrarSesionAsync(Guid sesion, Guid usuario, DateTime ahoraUtc, CancellationToken ct = default) =>
        await db
            .Sesiones.Where(s => s.Guid == sesion && s.UsuarioGuid == usuario && s.CerradaEn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.CerradaEn, ahoraUtc), ct) == 1;

    public Task<int> CerrarSesionesAsync(Guid usuario, DateTime ahoraUtc, Guid? excepto = null, CancellationToken ct = default) =>
        db
            .Sesiones.Where(s => s.UsuarioGuid == usuario && s.CerradaEn == null && s.Guid != (excepto ?? Guid.Empty))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.CerradaEn, ahoraUtc), ct);

    public async Task<(bool HayAnteriores, bool Conocido)> ComprobarOrigenAsync(
        Guid usuario,
        Guid? dispositivo,
        string? red,
        CancellationToken ct = default
    )
    {
        var anteriores = db.Sesiones.Where(s => s.UsuarioGuid == usuario);
        var conocido = await anteriores.AnyAsync(
            s => (dispositivo != null && s.DispositivoId == dispositivo) || (red != null && s.Red == red),
            ct
        );
        return (conocido || await anteriores.AnyAsync(ct), conocido);
    }

    public async Task<IReadOnlyList<Alerta>> UltimasAlertasAsync(Guid usuario, int cantidad, CancellationToken ct = default) =>
        await db.Alertas.AsNoTracking().Where(a => a.UsuarioGuid == usuario).OrderByDescending(a => a.Id).Take(cantidad).ToListAsync(ct);

    public async Task<bool> ConsumirPasoTotpAsync(Guid usuario, long paso, CancellationToken ct = default) =>
        await db
            .Usuarios.Where(u => u.Guid == usuario && (u.TotpUltimoPaso == null || u.TotpUltimoPaso < paso))
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.TotpUltimoPaso, paso), ct) == 1;

    public async Task<bool> ConsumirCodigoRecuperacionAsync(Guid usuario, string hash, DateTime ahoraUtc, CancellationToken ct = default) =>
        await db
            .CodigosRecuperacion.Where(c => c.UsuarioGuid == usuario && c.CodigoHash == hash && c.UsadoEn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.UsadoEn, ahoraUtc), ct) == 1;

    public async Task ReemplazarCodigosAsync(Guid usuario, IEnumerable<string> hashes, CancellationToken ct = default)
    {
        db.CodigosRecuperacion.RemoveRange(await db.CodigosRecuperacion.Where(c => c.UsuarioGuid == usuario).ToListAsync(ct));
        db.CodigosRecuperacion.AddRange(hashes.Select(h => new CodigoRecuperacion(usuario, h)));
    }

    public Task<int> CodigosDisponiblesAsync(Guid usuario, CancellationToken ct = default) =>
        db.CodigosRecuperacion.CountAsync(c => c.UsuarioGuid == usuario && c.UsadoEn == null, ct);

    public Task<int> BorrarSesionesAnterioresAsync(DateTime limiteUtc, CancellationToken ct = default) =>
        db.Sesiones.Where(s => s.Expira < limiteUtc).ExecuteDeleteAsync(ct);
}

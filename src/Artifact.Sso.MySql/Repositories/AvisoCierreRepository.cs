using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using Sso.Domain;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class AvisoCierreRepository(SsoDbContext db) : IAvisoCierreRepository
{
    public Task RegistrarParticipanteAsync(Guid sesion, string clienteId, CancellationToken ct = default) =>
        db.Database.ExecuteSqlAsync(
            $"INSERT IGNORE INTO `sesiones_clientes` (`SesionGuid`, `ClienteId`) VALUES ({sesion}, {clienteId})",
            ct
        );

    public async Task<IReadOnlyList<AvisoCierre>> PendientesAsync(
        int maximoIntentos,
        int cantidad,
        DateTime ahoraUtc,
        CancellationToken ct = default
    )
    {
        return await db
            .ParticipantesSesion.Where(p =>
                p.AvisadoEn == null && p.Intentos < maximoIntentos && (p.ProximoIntento == null || p.ProximoIntento <= ahoraUtc)
            )
            .Join(
                db.Sesiones.Where(s => s.CerradaEn != null),
                p => p.SesionGuid,
                s => s.Guid,
                (p, s) => new AvisoCierre(p.SesionGuid, s.UsuarioGuid, p.ClienteId, p.Intentos)
            )
            .Take(cantidad)
            .ToListAsync(ct);
    }

    public async Task<bool> ReservarAsync(AvisoCierre aviso, DateTime reintentarUtc, CancellationToken ct = default) =>
        await db
            .ParticipantesSesion.Where(p =>
                p.SesionGuid == aviso.SesionGuid && p.ClienteId == aviso.ClienteId && p.Intentos == aviso.Intentos && p.AvisadoEn == null
            )
            .ExecuteUpdateAsync(
                s => s.SetProperty(p => p.Intentos, p => p.Intentos + 1).SetProperty(p => p.ProximoIntento, reintentarUtc),
                ct
            ) == 1;

    public Task CompletarAsync(AvisoCierre aviso, DateTime ahoraUtc, CancellationToken ct = default) =>
        db
            .ParticipantesSesion.Where(p => p.SesionGuid == aviso.SesionGuid && p.ClienteId == aviso.ClienteId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.AvisadoEn, ahoraUtc), ct);
}

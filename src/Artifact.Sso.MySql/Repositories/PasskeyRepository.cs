using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using Sso.Domain;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class PasskeyRepository(SsoDbContext db) : IPasskeyRepository
{
    public void Agregar(Passkey passkey) => db.Passkeys.Add(passkey);
    public Task GuardarAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public Task<Passkey?> BuscarAsync(byte[] credencialId, CancellationToken ct = default) =>
        db.Passkeys.AsNoTracking().SingleOrDefaultAsync(p => p.CredencialId == credencialId, ct);

    public async Task<IReadOnlyList<Passkey>> DeUsuarioAsync(Guid usuario, CancellationToken ct = default) =>
        await db.Passkeys.AsNoTracking().Where(p => p.UsuarioGuid == usuario).OrderBy(p => p.FechaCreado).ToListAsync(ct);

    public async Task<bool> RegistrarUsoAsync(Guid passkey, long contador, DateTime ahoraUtc, CancellationToken ct = default) =>
        await db.Passkeys.Where(p => p.Guid == passkey && (p.Contador < contador || (p.Contador == 0 && contador == 0)))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.UltimoUso, ahoraUtc).SetProperty(p => p.Contador, contador), ct) == 1;

    public async Task<bool> BorrarAsync(Guid passkey, Guid usuario, CancellationToken ct = default) =>
        await db.Passkeys.Where(p => p.Guid == passkey && p.UsuarioGuid == usuario).ExecuteDeleteAsync(ct) == 1;

    public Task<int> BorrarTodasAsync(Guid usuario, CancellationToken ct = default) =>
        db.Passkeys.Where(p => p.UsuarioGuid == usuario).ExecuteDeleteAsync(ct);
}

using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using Sso.Domain;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class TokenRepository(SsoDbContext db) : ITokenRepository
{
    public void Agregar(TokenLargaDuracion token) => db.TokensLargaDuracion.Add(token);
    public Task GuardarAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public Task<TokenLargaDuracion?> BuscarPorHashAsync(string hash, CancellationToken ct = default) =>
        db.TokensLargaDuracion.AsNoTracking().SingleOrDefaultAsync(t => t.Hash == hash, ct);

    public async Task<IReadOnlyList<TokenLargaDuracion>> VigentesAsync(Guid usuario, DateTime ahoraUtc, CancellationToken ct = default)
    {
        return await db.TokensLargaDuracion.AsNoTracking().Where(t => t.UsuarioGuid == usuario && t.RevocadoEn == null && t.Expira > ahoraUtc)
            .OrderBy(t => t.Expira).ToListAsync(ct);
    }

    public Task RegistrarUsoAsync(Guid token, DateTime ahoraUtc, CancellationToken ct = default) =>
        db.TokensLargaDuracion.Where(t => t.Guid == token).ExecuteUpdateAsync(s => s.SetProperty(t => t.UltimoUso, ahoraUtc), ct);

    public async Task<bool> RevocarAsync(Guid token, Guid usuario, DateTime ahoraUtc, CancellationToken ct = default) =>
        await db.TokensLargaDuracion.Where(t => t.Guid == token && t.UsuarioGuid == usuario && t.RevocadoEn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevocadoEn, ahoraUtc), ct) == 1;

    public Task<int> RevocarTodosAsync(Guid usuario, DateTime ahoraUtc, CancellationToken ct = default) =>
        db.TokensLargaDuracion.Where(t => t.UsuarioGuid == usuario && t.RevocadoEn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevocadoEn, ahoraUtc), ct);

    public Task<int> BorrarAnterioresAsync(DateTime limiteUtc, CancellationToken ct = default) =>
        db.TokensLargaDuracion.Where(t => t.Expira < limiteUtc || t.RevocadoEn < limiteUtc).ExecuteDeleteAsync(ct);
}

namespace Sso.Domain.Puertos;

public interface ITokenRepository
{
    /// <summary>Queda pendiente: se guarda al auditarlo.</summary>
    void Agregar(TokenLargaDuracion token);
    Task<TokenLargaDuracion?> BuscarPorHashAsync(string hash, CancellationToken ct = default);

    /// <summary>Tokens del usuario sin revocar ni caducar.</summary>
    Task<IReadOnlyList<TokenLargaDuracion>> VigentesAsync(Guid usuario, DateTime ahoraUtc, CancellationToken ct = default);
    Task RegistrarUsoAsync(Guid token, DateTime ahoraUtc, CancellationToken ct = default);
    Task<bool> RevocarAsync(Guid token, Guid usuario, DateTime ahoraUtc, CancellationToken ct = default);
    Task<int> RevocarTodosAsync(Guid usuario, DateTime ahoraUtc, CancellationToken ct = default);
    Task<int> BorrarAnterioresAsync(DateTime limiteUtc, CancellationToken ct = default);
}

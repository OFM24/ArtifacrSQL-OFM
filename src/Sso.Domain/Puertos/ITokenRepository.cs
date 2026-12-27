namespace Sso.Domain.Puertos;

public interface ITokenRepository
{
    void Agregar(TokenLargaDuracion token);
    Task GuardarAsync(CancellationToken ct = default);
    Task<TokenLargaDuracion?> BuscarPorHashAsync(string hash, CancellationToken ct = default);

    /// <summary>Tokens del usuario sin revocar ni caducar.</summary>
    Task<IReadOnlyList<TokenLargaDuracion>> VigentesAsync(Guid usuario, CancellationToken ct = default);
    Task RegistrarUsoAsync(Guid token, CancellationToken ct = default);
    Task<bool> RevocarAsync(Guid token, Guid usuario, CancellationToken ct = default);
    Task<int> RevocarTodosAsync(Guid usuario, CancellationToken ct = default);
    Task<int> BorrarAnterioresAsync(DateTime limiteUtc, CancellationToken ct = default);
}

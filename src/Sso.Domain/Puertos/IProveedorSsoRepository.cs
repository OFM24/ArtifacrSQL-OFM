using Sso.Domain.Organizacion;

namespace Sso.Domain.Puertos;

/// <summary>SSO conocidos, con las identidades y los tokens que emiten. Todo se devuelve con los objetos y ascendientes que necesitan sus reglas.</summary>
public interface IProveedorSsoRepository
{
    Task<ProveedorSso?> BuscarAsync(string issuer, CancellationToken ct = default);
    Task<IdentidadSso?> BuscarIdentidadAsync(string issuer, string subject, CancellationToken ct = default);
    Task<IReadOnlyList<IdentidadSso>> IdentidadesAsync(Guid objeto, CancellationToken ct = default);
    Task<TokenSso?> BuscarTokenAsync(string hash, CancellationToken ct = default);

    void Agregar(ProveedorSso proveedor);
    void Agregar(IdentidadSso identidad);
    void Agregar(TokenSso token);
    Task GuardarAsync(CancellationToken ct = default);
}

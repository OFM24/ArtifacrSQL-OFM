namespace Sso.Domain.Puertos;

/// <summary>Roles por aplicación.</summary>
public interface IRolRepository
{
    Task<IReadOnlyList<RolAplicacion>> ListarAsync(string? clienteId = null, CancellationToken ct = default);
    Task<IReadOnlyList<RolAplicacion>> DeUsuarioAsync(Guid usuario, string? clienteId = null, CancellationToken ct = default);

    /// <summary>Devuelve false si la aplicación no existe o ya tiene un rol con ese nombre.</summary>
    Task<bool> CrearAsync(RolAplicacion rol, CancellationToken ct = default);
    Task<bool> BorrarAsync(Guid rol, CancellationToken ct = default);

    /// <summary>Deja al usuario exactamente con estos roles.</summary>
    Task EstablecerAsync(Guid usuario, IReadOnlyCollection<Guid> roles, CancellationToken ct = default);
}

namespace Sso.Domain.Puertos;

public interface IPasskeyRepository
{
    /// <summary>Queda pendiente: se guarda al auditarlo.</summary>
    void Agregar(Passkey passkey);
    Task<Passkey?> BuscarAsync(byte[] credencialId, CancellationToken ct = default);
    Task<IReadOnlyList<Passkey>> DeUsuarioAsync(Guid usuario, CancellationToken ct = default);

    /// <summary>Anota el uso. Devuelve false si el contador no avanza, señal de una credencial clonada o una respuesta repetida.</summary>
    Task<bool> RegistrarUsoAsync(Guid passkey, long contador, DateTime ahoraUtc, CancellationToken ct = default);
    Task<bool> BorrarAsync(Guid passkey, Guid usuario, CancellationToken ct = default);
    Task<int> BorrarTodasAsync(Guid usuario, CancellationToken ct = default);
}

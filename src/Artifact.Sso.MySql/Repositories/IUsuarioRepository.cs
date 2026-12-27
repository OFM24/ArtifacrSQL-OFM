using Artifact.Sso.MySql.Entities;

namespace Artifact.Sso.MySql.Repositories;

public interface IUsuarioRepository
{
    /// <summary>Busca por GUID con su objeto y su rol.</summary>
    Task<Usuario?> ObtenerAsync(Guid guid, CancellationToken ct = default);

    /// <summary>Busca por nombre de usuario o email, con su objeto y su rol.</summary>
    Task<Usuario?> BuscarPorLoginAsync(string identificador, CancellationToken ct = default);

    Task<Usuario?> BuscarPorApiSecretAsync(string apiSecret, CancellationToken ct = default);
    Task<bool> ExisteAsync(string nombreUsuario, string email, CancellationToken ct = default);
    Task<bool> HayAdministradorAsync(CancellationToken ct = default);
    Task<IReadOnlyList<string>> UltimosPasswordHashAsync(Guid guid, int cantidad, CancellationToken ct = default);

    /// <summary>Suma un fallo de forma atómica y bloquea temporalmente al alcanzar el máximo. Devuelve true si bloqueó.</summary>
    Task<bool> RegistrarFalloAsync(Guid guid, int maximo, DateTime bloqueadoHastaUtc, CancellationToken ct = default);

    void Agregar(Usuario usuario);
    void AgregarHistorico(Usuario usuario);
    void Auditar(Guid? usuarioGuid, ResultadoAcceso resultado, string? ip);
    Task GuardarAsync(CancellationToken ct = default);
}

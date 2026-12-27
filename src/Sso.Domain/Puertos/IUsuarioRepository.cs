namespace Sso.Domain.Puertos;

public interface IUsuarioRepository
{
    /// <summary>Busca por GUID con su objeto y su rol.</summary>
    Task<Usuario?> ObtenerAsync(Guid guid, CancellationToken ct = default);

    /// <summary>Busca por nombre de usuario o email, con su objeto y su rol.</summary>
    Task<Usuario?> BuscarPorLoginAsync(string identificador, CancellationToken ct = default);

    Task<Usuario?> BuscarPorApiSecretAsync(string apiSecret, CancellationToken ct = default);
    Task<bool> ExisteAsync(NombreUsuario nombreUsuario, Email email, CancellationToken ct = default);
    Task<bool> HayAdministradorAsync(CancellationToken ct = default);

    /// <summary>Usuarios cuyo nombre o email empieza por el texto, con su objeto y su rol.</summary>
    Task<IReadOnlyList<Usuario>> ListarAsync(string? texto, int cantidad, CancellationToken ct = default);
    Task<IReadOnlyList<Rol>> RolesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<string>> UltimosPasswordHashAsync(Guid guid, int cantidad, CancellationToken ct = default);

    /// <summary>Suma un fallo de forma atómica y bloquea temporalmente al alcanzar el máximo. Devuelve true si bloqueó.</summary>
    Task<bool> RegistrarFalloAsync(Guid guid, int maximo, DateTime bloqueadoHastaUtc, CancellationToken ct = default);

    void Agregar(Usuario usuario);
    void AgregarHistorico(Usuario usuario);
    /// <exception cref="UsuarioDuplicadoException">El nombre o el email ya existen.</exception>
    Task GuardarAsync(CancellationToken ct = default);
}

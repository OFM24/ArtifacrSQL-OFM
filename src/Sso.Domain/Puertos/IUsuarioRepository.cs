namespace Sso.Domain.Puertos;

public interface IUsuarioRepository
{
    /// <summary>Las búsquedas de un usuario traen su objeto con su tipo y los ascendientes, y su rol con los permisos.</summary>
    Task<Usuario?> ObtenerAsync(Guid guid, CancellationToken ct = default);

    /// <summary>Busca por nombre de usuario o email.</summary>
    Task<Usuario?> BuscarPorLoginAsync(string identificador, CancellationToken ct = default);

    Task<Usuario?> BuscarPorApiSecretAsync(string apiSecret, DateTime ahoraUtc, CancellationToken ct = default);
    Task<bool> ExisteAsync(NombreUsuario nombreUsuario, Email email, CancellationToken ct = default);
    Task<bool> HayAdministradorAsync(CancellationToken ct = default);

    /// <summary>Usuarios cuyo nombre o email empieza por el texto, con su rol pero sin ascendientes ni permisos.</summary>
    /// <param name="ramas">Solo los que cuelgan de estos objetos, a cualquier nivel. Nulo: todos.</param>
    Task<IReadOnlyList<Usuario>> ListarAsync(
        string? texto,
        int cantidad,
        IReadOnlyCollection<Guid>? ramas = null,
        CancellationToken ct = default
    );

    /// <summary>Todos los roles, con sus permisos.</summary>
    Task<IReadOnlyList<Rol>> RolesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<string>> UltimosPasswordHashAsync(Guid guid, int cantidad, CancellationToken ct = default);

    /// <summary>Suma un fallo de forma atómica y bloquea temporalmente al alcanzar el máximo. Devuelve true si bloqueó.</summary>
    Task<bool> RegistrarFalloAsync(Guid guid, int maximo, DateTime bloqueadoHastaUtc, CancellationToken ct = default);

    void Agregar(Usuario usuario);
    void AgregarHistorico(Usuario usuario, DateTime ahoraUtc);

    /// <exception cref="UsuarioDuplicadoException">El nombre o el email ya existen.</exception>
    Task GuardarAsync(CancellationToken ct = default);
}

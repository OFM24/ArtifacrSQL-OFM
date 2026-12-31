namespace Sso.Domain;

/// <summary>Rol que solo tiene sentido en una aplicación. Viaja en los tokens que se emiten para ella.</summary>
public class RolAplicacion
{
    public const int NombreMaximo = 50;

    private RolAplicacion() { }

    public RolAplicacion(string clienteId, string nombre)
    {
        nombre = nombre.Trim();
        if (nombre.Length is 0 or > NombreMaximo || !nombre.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or ':'))
            throw new DominioException($"El rol admite hasta {NombreMaximo} letras sin acentos, números y los signos . - _ :");
        (ClienteId, Nombre) = (clienteId, nombre);
    }

    public Guid Guid { get; private set; } = Guid.NewGuid();
    public string ClienteId { get; private set; } = null!;
    public string Nombre { get; private set; } = null!;
}

public class AsignacionRol
{
    private AsignacionRol() { }

    public AsignacionRol(Guid usuarioGuid, Guid rolGuid) => (UsuarioGuid, RolGuid) = (usuarioGuid, rolGuid);

    public Guid UsuarioGuid { get; private set; }
    public Guid RolGuid { get; private set; }
}

namespace Sso.Domain;

/// <summary>Conjunto de permisos con nombre. Los crean los scripts SQL; la aplicación solo los lee.</summary>
public class Rol
{
    private readonly List<PermisoRegistrado> _permisos = [];

    private Rol() { }

    public Rol(Guid guid, CodigoRol codigo, bool esGlobal, params IEnumerable<PermisoRegistrado> permisos)
    {
        (Guid, Codigo, Nombre, EsGlobal) = (guid, codigo, codigo.ToString(), esGlobal);
        _permisos.AddRange(permisos);
    }

    public Guid Guid { get; private set; }
    public CodigoRol Codigo { get; private set; }

    /// <summary>Para mostrar. Los tokens llevan <see cref="Codigo"/>.</summary>
    public string Nombre { get; private set; } = null!;
    public string? Descripcion { get; private set; }

    /// <summary>Vale para todo el árbol, y no solo para la empresa del usuario y su rama.</summary>
    public bool EsGlobal { get; private set; }
    public IReadOnlyCollection<PermisoRegistrado> Permisos => _permisos;

    /// <summary>Permite administrar algo. Para saber si lo hace un usuario, <see cref="Organizacion.Autoridad.Administra"/>: también cuentan sus accesos.</summary>
    public bool Administra => _permisos.Count > 0;

    /// <summary>Los permisos sin empresa a la que limitarlos solo cuentan en un rol global, aunque la tabla los asigne a otro.</summary>
    public bool Concede(Permiso permiso) => (EsGlobal || !permiso.ExigeRolGlobal()) && _permisos.Any(p => p.Codigo == permiso);
}

/// <summary>Coincide con la columna Codigo de la tabla roles: añadir uno requiere un script.</summary>
public enum CodigoRol
{
    Admin,
    AdminEmpresa,
    Usuario,
}

/// <summary>Fila de la tabla permisos. En el código se usa <see cref="Permiso"/>.</summary>
public class PermisoRegistrado
{
    private PermisoRegistrado() { }

    public PermisoRegistrado(Guid guid, Permiso codigo) => (Guid, Codigo, Descripcion) = (guid, codigo, codigo.ToString());

    public Guid Guid { get; private set; }
    public Permiso Codigo { get; private set; }
    public string Descripcion { get; private set; } = null!;
}

public class RolPermiso
{
    private RolPermiso() { }

    public Guid RolGuid { get; private set; }
    public Guid PermisoGuid { get; private set; }
}

/// <summary>Coincide con la columna Codigo de la tabla permisos: añadir uno requiere un script.</summary>
public enum Permiso
{
    VerUsuarios,
    GestionarUsuarios,
    VerEmpresas,
    GestionarEmpresas,
    GestionarAplicaciones,
    GestionarRoles,
    GestionarSso,
    VerAuditoria,
}

public static class PermisoExtensions
{
    /// <summary>Afecta a todas las empresas: no se puede limitar a una.</summary>
    public static bool ExigeRolGlobal(this Permiso permiso) =>
        permiso is Permiso.GestionarAplicaciones or Permiso.GestionarRoles or Permiso.GestionarSso or Permiso.VerAuditoria;
}

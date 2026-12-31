using Sso.Domain.Organizacion;

namespace Sso.Domain.Tests;

/// <summary>Los tipos y roles que crean los scripts 009 y 010. Un test comprueba que coinciden.</summary>
public static class Catalogo
{
    public static readonly TipoObjeto TipoEmpresa = new(TiposObjeto.Empresa, "Empresa", "Empresa", true, TiposObjeto.Empresa);
    public static readonly TipoObjeto TipoUnidad = new(
        TiposObjeto.Unidad,
        "Unidad",
        "Unidad",
        false,
        TiposObjeto.Empresa,
        TiposObjeto.Unidad
    );
    public static readonly TipoObjeto TipoUsuario = new(
        TiposObjeto.Usuario,
        "Usuario",
        "Usuario",
        true,
        TiposObjeto.Empresa,
        TiposObjeto.Unidad
    );
    public static readonly TipoObjeto TipoRecurso = new(
        TiposObjeto.Recurso,
        "Recurso",
        "Recurso",
        false,
        TiposObjeto.Empresa,
        TiposObjeto.Unidad,
        TiposObjeto.Recurso
    );
    public static readonly TipoObjeto TipoProveedor = new(
        TiposObjeto.ProveedorSso,
        "ProveedorSso",
        "Proveedor de SSO",
        true,
        TiposObjeto.Empresa
    );
    public static readonly TipoObjeto[] Tipos = [TipoEmpresa, TipoUnidad, TipoUsuario, TipoRecurso, TipoProveedor];

    public static readonly PermisoRegistrado[] Permisos =
    [
        .. Enum.GetValues<Permiso>().Select((p, i) => new PermisoRegistrado(new Guid($"0c000000-0000-4000-8000-{i + 1:D12}"), p)),
    ];
    public static readonly Rol RolAdmin = new(new("0b000000-0000-4000-8000-000000000001"), CodigoRol.Admin, true, Permisos);
    public static readonly Rol RolAdminEmpresa = new(
        new("0b000000-0000-4000-8000-000000000002"),
        CodigoRol.AdminEmpresa,
        false,
        Permisos.Where(p => !p.Codigo.ExigeRolGlobal())
    );
    public static readonly Rol RolUsuario = new(new("0b000000-0000-4000-8000-000000000003"), CodigoRol.Usuario, false);
    public static readonly Rol[] Roles = [RolAdmin, RolAdminEmpresa, RolUsuario];

    public static Usuario NuevoUsuario(string nombre, Rol? rol = null, Objeto? en = null)
    {
        var usuario = Usuario.Registrar(NombreUsuario.Crear(nombre), Email.Crear(nombre + "@example.com"), TipoUsuario, rol ?? RolUsuario);
        if (en is not null)
            usuario.AsignarA(en);
        usuario.EstablecerPassword("hash", DateTime.UtcNow, TimeSpan.FromDays(1));
        return usuario;
    }
}

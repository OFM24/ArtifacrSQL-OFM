namespace Sso.Domain.Organizacion;

/// <summary>Lo que un usuario puede hacer en CORE: su rol en su empresa y su rama, o en todo si es global, más sus accesos vigentes.</summary>
public class Autoridad
{
    private readonly List<(Guid Raiz, Rol Rol)> _ambitos;

    /// <param name="accesos">Los del usuario, con su rol y los permisos de este.</param>
    public Autoridad(Usuario usuario, IEnumerable<Acceso> accesos, DateTime ahoraUtc)
    {
        Usuario = usuario;
        _ambitos = [.. accesos.Where(a => a.EstaVigente(ahoraUtc)).Select(a => (a.ObjetoGuid, a.Rol))];
        if (usuario.Objeto.EmpresaMasCercana is { } empresa)
            _ambitos.Add((empresa.Guid, usuario.Rol));
    }

    public Usuario Usuario { get; }

    /// <summary>Puede administrar algo, por su rol o por un acceso vigente. Es a quien se le puede exigir segundo factor.</summary>
    /// <remarks>El rol cuenta aunque aún no tenga empresa: empezaría a valer con la sesión ya abierta.</remarks>
    public bool Administra => Usuario.Rol.Administra || _ambitos.Any(a => a.Rol.Administra);

    /// <summary>Lo tiene sobre algo, aunque no sea sobre todo.</summary>
    public bool Tiene(Permiso permiso) => EsGlobal(permiso) || _ambitos.Any(a => a.Rol.Concede(permiso));

    /// <param name="objeto">Nulo para lo que no está dentro de ninguna empresa, como crear una raíz: exige un rol global.</param>
    public bool Puede(Permiso permiso, Objeto? objeto) =>
        EsGlobal(permiso) || (objeto is not null && _ambitos.Any(a => a.Rol.Concede(permiso) && objeto.EstaEn(a.Raiz)));

    /// <summary>Raíces de las ramas donde tiene el permiso, o null si es en todo.</summary>
    public IReadOnlyCollection<Guid>? Ramas(Permiso permiso) =>
        EsGlobal(permiso) ? null : [.. _ambitos.Where(a => a.Rol.Concede(permiso)).Select(a => a.Raiz).Distinct()];

    /// <summary>Nadie da un rol con permisos que él no tiene sobre ese mismo objeto.</summary>
    public bool PuedeAsignar(Rol rol, Objeto? objeto) =>
        (!rol.EsGlobal || Usuario.Rol.EsGlobal) && rol.Permisos.All(p => !rol.Concede(p.Codigo) || Puede(p.Codigo, objeto));

    /// <summary>Tampoco administra la cuenta de alguien con más permisos que él.</summary>
    public bool PuedeGestionar(Usuario otro) => Puede(Permiso.GestionarUsuarios, otro.Objeto) && PuedeAsignar(otro.Rol, otro.Objeto);

    private bool EsGlobal(Permiso permiso) => Usuario.Rol.EsGlobal && Usuario.Rol.Concede(permiso);
}

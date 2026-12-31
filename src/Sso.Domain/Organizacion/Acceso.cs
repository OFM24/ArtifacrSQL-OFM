namespace Sso.Domain.Organizacion;

/// <summary>Rol adicional de un usuario sobre otra rama del árbol, además del que tiene en su empresa.</summary>
public class Acceso
{
    private Acceso() { }

    public Acceso(Guid usuarioGuid, Objeto objeto, Rol rol, DateTime desdeUtc, DateTime? hastaUtc = null)
    {
        if (rol.EsGlobal)
            throw new DominioException($"El rol {rol.Nombre} vale para todo: no se puede limitar a una rama.");
        Vigencia.Comprobar(desdeUtc, hastaUtc);
        UsuarioGuid = usuarioGuid;
        (Objeto, ObjetoGuid) = (objeto, objeto.Guid);
        (Rol, RolGuid) = (rol, rol.Guid);
        (Desde, Hasta) = (desdeUtc, hastaUtc);
    }

    public Guid Guid { get; private set; } = Guid.CreateVersion7();
    public Guid UsuarioGuid { get; private set; }
    public Guid ObjetoGuid { get; private set; }
    public Objeto Objeto { get; private set; } = null!;
    public Guid RolGuid { get; private set; }
    public Rol Rol { get; private set; } = null!;
    public DateTime Desde { get; private set; }
    public DateTime? Hasta { get; private set; }

    public bool EstaVigente(DateTime ahoraUtc) => Vigencia.Incluye(Desde, Hasta, ahoraUtc);
}

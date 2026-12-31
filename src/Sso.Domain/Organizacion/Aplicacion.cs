namespace Sso.Domain.Organizacion;

/// <summary>Aplicación que se puede asignar a empresas. No está en el árbol: la misma la usan muchas.</summary>
public class Aplicacion
{
    public const int NombreMaximo = 100;

    private Aplicacion() { }

    public Aplicacion(string nombre, string? clientId = null)
    {
        Renombrar(nombre);
        ClientId = clientId;
    }

    public Guid Guid { get; private set; } = Guid.CreateVersion7();
    public string Nombre { get; private set; } = null!;

    /// <summary>Su registro en el SSO, donde están su secreto y sus URL.</summary>
    public string? ClientId { get; private set; }
    public bool Enabled { get; private set; } = true;

    public void Renombrar(string nombre) => Nombre = Texto.Obligatorio(nombre, NombreMaximo, "El nombre");

    public void Habilitar() => Enabled = true;

    /// <summary>Nadie puede entrar en ella, aunque su empresa la tenga asignada.</summary>
    public void Deshabilitar() => Enabled = false;
}

/// <summary>Permite a los usuarios de una empresa entrar en una aplicación. Sus filiales necesitan la suya.</summary>
public class EmpresaAplicacion
{
    private EmpresaAplicacion() { }

    public EmpresaAplicacion(Guid empresaGuid, Guid aplicacionGuid, DateTime desdeUtc, DateTime? hastaUtc = null)
    {
        Vigencia.Comprobar(desdeUtc, hastaUtc);
        (EmpresaGuid, AplicacionGuid, Desde, Hasta) = (empresaGuid, aplicacionGuid, desdeUtc, hastaUtc);
    }

    public Guid EmpresaGuid { get; private set; }
    public Guid AplicacionGuid { get; private set; }
    public DateTime Desde { get; private set; }
    public DateTime? Hasta { get; private set; }

    public bool EstaVigente(DateTime ahoraUtc) => Vigencia.Incluye(Desde, Hasta, ahoraUtc);
}

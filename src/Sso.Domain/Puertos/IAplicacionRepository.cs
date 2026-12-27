using Sso.Domain.Organizacion;

namespace Sso.Domain.Puertos;

/// <summary>Aplicaciones y las empresas que pueden usarlas.</summary>
public interface IAplicacionRepository
{
    Task<IReadOnlyList<Aplicacion>> ListarAsync(CancellationToken ct = default);
    Task<Aplicacion?> BuscarAsync(string clientId, CancellationToken ct = default);

    /// <summary>Crea la aplicación de un cliente del SSO, o actualiza su nombre.</summary>
    Task RegistrarAsync(string clientId, string nombre, CancellationToken ct = default);

    /// <summary>Habilitadas y con la asignación vigente.</summary>
    Task<IReadOnlyList<Aplicacion>> DisponiblesAsync(Guid empresa, DateTime ahoraUtc, CancellationToken ct = default);
    Task<bool> EstaDisponibleAsync(Guid empresa, string clientId, DateTime ahoraUtc, CancellationToken ct = default);
    Task<IReadOnlyList<EmpresaAplicacion>> AsignacionesAsync(Guid empresa, CancellationToken ct = default);

    /// <summary>Quedan pendientes hasta guardar.</summary>
    void Asignar(EmpresaAplicacion asignacion);
    void Retirar(EmpresaAplicacion asignacion);
}

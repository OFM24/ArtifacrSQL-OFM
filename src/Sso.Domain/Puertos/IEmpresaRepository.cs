using Sso.Domain.Organizacion;

namespace Sso.Domain.Puertos;

public interface IEmpresaRepository
{
    /// <summary>Con su objeto, el tipo y todos los ascendientes.</summary>
    Task<Empresa?> ObtenerAsync(Guid guid, CancellationToken ct = default);

    /// <summary>La empresa cuyo objeto es este.</summary>
    Task<Empresa?> DeObjetoAsync(Guid objeto, CancellationToken ct = default);

    /// <summary>Por razón social, con su objeto pero sin ascendientes.</summary>
    /// <param name="ramas">Solo las que cuelgan de estos objetos, a cualquier nivel. Nulo: todas.</param>
    Task<IReadOnlyList<Empresa>> ListarAsync(IReadOnlyCollection<Guid>? ramas = null, CancellationToken ct = default);

    void Agregar(Empresa empresa);

    /// <exception cref="IdentificadorFiscalDuplicadoException">Lo tiene otra empresa.</exception>
    Task GuardarAsync(CancellationToken ct = default);
}

using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Sso.Domain;
using Sso.Domain.Organizacion;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class EmpresaRepository(SsoDbContext db) : IEmpresaRepository
{
    public async Task<Empresa?> ObtenerAsync(Guid guid, CancellationToken ct = default)
    {
        var empresa = await db.Empresas.Include(e => e.Objeto.Tipo.Padres).SingleOrDefaultAsync(e => e.Guid == guid, ct);
        await db.CargarLinajeAsync(empresa?.Objeto, ct);
        return empresa;
    }

    public Task<Empresa?> DeObjetoAsync(Guid objeto, CancellationToken ct = default) =>
        db.Empresas.SingleOrDefaultAsync(e => e.ObjetoGuid == objeto, ct);

    public async Task<IReadOnlyList<Empresa>> ListarAsync(IReadOnlyCollection<Guid>? ramas = null, CancellationToken ct = default)
    {
        IQueryable<Empresa> empresas = db.Empresas;
        if (ramas is not null)
        {
            var objetos = db.Ramas(ramas);
            empresas = empresas.Where(e => objetos.Any(o => o.Guid == e.ObjetoGuid));
        }
        return await empresas.AsNoTracking().Include(e => e.Objeto).OrderBy(e => e.RazonSocial).ToListAsync(ct);
    }

    public void Agregar(Empresa empresa) => db.Empresas.Add(empresa);

    public async Task GuardarAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            throw new IdentificadorFiscalDuplicadoException(ex);
        }
    }
}

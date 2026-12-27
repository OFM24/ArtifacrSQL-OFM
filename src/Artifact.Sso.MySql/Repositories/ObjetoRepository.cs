using System.Data;
using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Sso.Domain.Organizacion;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class ObjetoRepository(SsoDbContext db) : IObjetoRepository
{
    private const string Bloqueo = "LEFT(CONCAT('arbol:', DATABASE()), 64)";
    private DatabaseFacade Bd => db.Database;

    public async Task<Objeto?> ObtenerAsync(Guid guid, CancellationToken ct = default)
    {
        var objeto = await db.Objetos.Include(o => o.Tipo.Padres).SingleOrDefaultAsync(o => o.Guid == guid, ct);
        await db.CargarLinajeAsync(objeto, ct);
        return objeto;
    }

    public Task<TipoObjeto> TipoAsync(Guid guid, CancellationToken ct = default) => db.TiposObjeto.Include(t => t.Padres).SingleAsync(t => t.Guid == guid, ct);

    public async Task<IReadOnlyList<Objeto>> RamaAsync(Guid raiz, CancellationToken ct = default) => await db.Ramas([raiz]).AsNoTracking().ToListAsync(ct);

    public async Task<IAsyncDisposable> BloquearArbolAsync(CancellationToken ct = default)
    {
        // El bloqueo pertenece a la conexión: se mantiene abierta hasta liberarlo.
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            if (await EscalarAsync($"SELECT GET_LOCK({Bloqueo}, 10)", ct) != 1) throw new TimeoutException("Otra operación está moviendo ramas del árbol.");
        }
        catch
        {
            await db.Database.CloseConnectionAsync();
            throw;
        }
        db.ChangeTracker.Clear();
        return new Liberador(this);
    }

    public void Agregar(Objeto objeto) => db.Objetos.Add(objeto);

    public Task GuardarAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    private async Task<long> EscalarAsync(string sql, CancellationToken ct)
    {
        await using var orden = db.Database.GetDbConnection().CreateCommand();
        orden.CommandText = sql;
        return await orden.ExecuteScalarAsync(ct) is long valor ? valor : 0;
    }

    private sealed class Liberador(ObjetoRepository repositorio) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            var bd = repositorio.Bd;
            try
            {
                // Si la conexión se ha roto, MySQL ya lo ha liberado.
                if (bd.GetDbConnection().State == ConnectionState.Open) await repositorio.EscalarAsync($"SELECT RELEASE_LOCK({Bloqueo})", CancellationToken.None);
            }
            finally
            {
                await bd.CloseConnectionAsync();
            }
        }
    }
}

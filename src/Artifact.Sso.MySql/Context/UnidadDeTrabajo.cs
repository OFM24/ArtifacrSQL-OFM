using Microsoft.EntityFrameworkCore;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Context;

public class UnidadDeTrabajo(SsoDbContext db) : IUnidadDeTrabajo
{
    public Task<T> EnTransaccionAsync<T>(Func<Task<T>> trabajo, CancellationToken ct = default) =>
        db
            .Database.CreateExecutionStrategy()
            .ExecuteAsync(
                async cancelacion =>
                {
                    await using var transaccion = await db.Database.BeginTransactionAsync(cancelacion);
                    try
                    {
                        var resultado = await trabajo();
                        await transaccion.CommitAsync(cancelacion);
                        return resultado;
                    }
                    catch
                    {
                        db.ChangeTracker.Clear(); // Lo cambiado en memoria ya no coincide con la base de datos.
                        throw;
                    }
                },
                ct
            );
}

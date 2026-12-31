using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using Sso.Domain;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class AuditoriaRepository(SsoDbContext db, ISelloAuditoria sello) : IAuditoriaRepository
{
    private const int Lote = 1000;

    public async Task RegistrarAsync(EventoAuditoria evento, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is not null)
            await EncadenarAsync(evento, ct); // La confirma, o la repite entera, quien la abrió.
        else
            await db
                .Database.CreateExecutionStrategy()
                .ExecuteAsync(
                    async cancelacion =>
                    {
                        await using var transaccion = await db.Database.BeginTransactionAsync(cancelacion);
                        await EncadenarAsync(evento, cancelacion);
                        await transaccion.CommitAsync(cancelacion);
                    },
                    ct
                );
        db.ChangeTracker.AcceptAllChanges();
    }

    private async Task EncadenarAsync(EventoAuditoria evento, CancellationToken ct)
    {
        // El bloqueo de la fila pone en orden a las instancias que escriben a la vez.
        var cadena = (
            await db.CadenaAuditoria.FromSql($"SELECT * FROM `auditoria_cadena` WHERE `Id` = 1 FOR UPDATE").AsNoTracking().ToListAsync(ct)
        ).Single();
        evento.Sellar(cadena.Ultimo + 1, cadena.Sello, sello.Sellar);
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO `auditoria` (`Id`, `Fecha`, `Tipo`, `Resultado`, `UsuarioGuid`, `ActorGuid`, `Ip`, `Dispositivo`, `Detalle`, `Sello`)
            VALUES ({evento.Id}, {evento.Fecha}, {(int)evento.Tipo}, {(int?)
                evento.Resultado}, {evento.UsuarioGuid}, {evento.ActorGuid}, {evento.Ip}, {evento.Dispositivo}, {evento.Detalle}, {evento.Sello})
            """,
            ct
        );
        await db.Database.ExecuteSqlAsync(
            $"UPDATE `auditoria_cadena` SET `Ultimo` = {evento.Id}, `Sello` = {evento.Sello} WHERE `Id` = 1",
            ct
        );
        await db.SaveChangesAsync(acceptAllChangesOnSuccess: false, ct); // Si hay que reintentar, los cambios siguen pendientes.
    }

    public async Task<IReadOnlyList<EventoAuditoria>> UltimosAsync(
        Guid? usuario,
        int cantidad,
        long? antesDe = null,
        CancellationToken ct = default
    ) =>
        await db
            .Auditoria.AsNoTracking()
            .Where(e => (usuario == null || e.UsuarioGuid == usuario) && (antesDe == null || e.Id < antesDe))
            .OrderByDescending(e => e.Id)
            .Take(cantidad)
            .ToListAsync(ct);

    public async Task<long?> BuscarAlteracionAsync(CancellationToken ct = default)
    {
        // Se lee antes el final: lo que se añada mientras tanto no cuenta.
        var final = await db.CadenaAuditoria.AsNoTracking().SingleAsync(ct);
        var (anterior, esperado) = (new string('0', 64), 1L);
        while (esperado <= final.Ultimo)
        {
            var eventos = await db
                .Auditoria.AsNoTracking()
                .Where(e => e.Id >= esperado && e.Id <= final.Ultimo)
                .OrderBy(e => e.Id)
                .Take(Lote)
                .ToListAsync(ct);
            if (eventos.Count == 0)
                return esperado;
            foreach (var evento in eventos)
            {
                if (evento.Id != esperado || !evento.EsAutentico(anterior, sello.Sellar))
                    return esperado;
                (anterior, esperado) = (evento.Sello, esperado + 1);
            }
        }
        return anterior == final.Sello ? null : final.Ultimo;
    }
}

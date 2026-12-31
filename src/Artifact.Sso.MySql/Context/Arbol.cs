using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Sso.Domain.Organizacion;

namespace Artifact.Sso.MySql.Context;

/// <summary>Consultas recursivas sobre los objetos. UNION, y no UNION ALL, para que terminen aunque alguien cree un ciclo a mano.</summary>
internal static class Arbol
{
    /// <summary>El objeto y sus ascendientes. Al cargarlos con seguimiento, EF los enlaza entre sí.</summary>
    public static IQueryable<Objeto> Linaje(this SsoDbContext db, Guid objeto) =>
        db.Objetos.FromSql(
            $"""
            SELECT * FROM `objetos` WHERE `Guid` IN (
              WITH RECURSIVE linaje AS (
                SELECT `Guid`, `PadreGuid` FROM `objetos` WHERE `Guid` = {objeto}
                UNION SELECT o.`Guid`, o.`PadreGuid` FROM `objetos` o JOIN linaje l ON o.`Guid` = l.`PadreGuid`)
              SELECT `Guid` FROM linaje)
            """
        );

    /// <summary>Esos objetos y todo lo que cuelga de ellos.</summary>
    public static IQueryable<Objeto> Ramas(this SsoDbContext db, IReadOnlyCollection<Guid> raices)
    {
        if (raices.Count == 0)
            return db.Objetos.Where(_ => false);
        var parametros = string.Join(", ", raices.Select((_, i) => $"{{{i}}}"));
        return db.Objetos.FromSql(
            FormattableStringFactory.Create(
                $$"""
                SELECT * FROM `objetos` WHERE `Guid` IN (
                  WITH RECURSIVE rama AS (
                    SELECT `Guid` FROM `objetos` WHERE `Guid` IN ({{parametros}})
                    UNION SELECT o.`Guid` FROM `objetos` o JOIN rama r ON o.`PadreGuid` = r.`Guid`)
                  SELECT `Guid` FROM rama)
                """,
                [.. raices.Cast<object>()]
            )
        );
    }

    /// <summary>Las reglas del dominio miran hacia arriba: necesitan los ascendientes en memoria.</summary>
    public static async Task CargarLinajeAsync(this SsoDbContext db, Objeto? objeto, CancellationToken ct)
    {
        if (objeto?.PadreGuid is { } padre)
            await db.Linaje(padre).LoadAsync(ct);
    }
}

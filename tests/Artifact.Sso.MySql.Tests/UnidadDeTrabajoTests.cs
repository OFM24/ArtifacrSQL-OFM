using Artifact.Sso.MySql.Context;
using Artifact.Sso.MySql.Repositories;
using Microsoft.EntityFrameworkCore;
using Sso.Domain;
using Sso.Domain.Puertos;
using Sso.Domain.Tests;

namespace Artifact.Sso.MySql.Tests;

public class UnidadDeTrabajoTests(MySqlFixture bd) : IClassFixture<MySqlFixture>
{
    private sealed class SelloDePrueba : ISelloAuditoria
    {
        public string Sellar(string contenido) => Secretos.Hash("clave" + contenido);
    }

    [Fact]
    public async Task Una_unidad_de_trabajo_guarda_todo_o_nada_auditoria_incluida()
    {
        var usuario = await bd.GuardarAsync(Catalogo.NuevoUsuario("u" + Guid.NewGuid().ToString("N")[..12]));
        async Task<bool> BloquearAsync(bool cortar)
        {
            await using var db = bd.CrearContexto();
            return await new UnidadDeTrabajo(db).EnTransaccionAsync(async () =>
            {
                (await db.Usuarios.SingleAsync(u => u.Guid == usuario.Guid)).Bloquear();
                await new AuditoriaRepository(db, new SelloDePrueba()).RegistrarAsync(
                    new(TipoEvento.AdministracionUsuario, usuario.Guid, DateTime.UtcNow, null, null, "bloquear", null)
                );
                return cortar ? throw new IOException("corte") : true;
            });
        }
        async Task<(bool, int)> EstadoAsync()
        {
            await using var db = bd.CrearContexto();
            return (
                (await db.Usuarios.SingleAsync(u => u.Guid == usuario.Guid)).Blocked,
                await db.Auditoria.CountAsync(e => e.UsuarioGuid == usuario.Guid)
            );
        }
        await Assert.ThrowsAsync<IOException>(() => BloquearAsync(cortar: true));
        Assert.Equal((false, 0), await EstadoAsync());
        Assert.True(await BloquearAsync(cortar: false));
        Assert.Equal((true, 1), await EstadoAsync());
    }
}

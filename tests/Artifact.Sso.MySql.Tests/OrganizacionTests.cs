using Artifact.Sso.MySql.Migrations;
using Artifact.Sso.MySql.Repositories;
using DbUp;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Sso.Domain;
using Sso.Domain.Organizacion;
using static Sso.Domain.Tests.Catalogo;

namespace Artifact.Sso.MySql.Tests;

public class OrganizacionTests(MySqlFixture bd) : IClassFixture<MySqlFixture>
{
    private static string Id() => Guid.NewGuid().ToString("N")[..12];

    private Task<Empresa> EmpresaAsync(Empresa? matriz = null, string? fiscal = null) =>
        bd.GuardarAsync(new Empresa(TipoEmpresa, "Empresa " + Id(), fiscal is null ? null : IdentificadorFiscal.Crear(fiscal), matriz));

    [Fact]
    public async Task Los_catalogos_de_los_scripts_coinciden_con_el_codigo()
    {
        await using var db = bd.CrearContexto();
        Assert.Equal(
            Tipos.Select(t => (t.Guid, t.Codigo, t.PuedeSerRaiz, string.Join(',', t.Padres.Select(p => p.PadreGuid).Order()))),
            (await db.TiposObjeto.Include(t => t.Padres).OrderBy(t => t.Guid).ToListAsync()).Select(t =>
                (t.Guid, t.Codigo, t.PuedeSerRaiz, string.Join(',', t.Padres.Select(p => p.PadreGuid).Order()))
            )
        );
        Assert.Equal(
            Permisos.Select(p => (p.Guid, p.Codigo)),
            (await db.Permisos.OrderBy(p => p.Guid).ToListAsync()).Select(p => (p.Guid, p.Codigo))
        );
        Assert.Equal(
            Roles.Select(r => (r.Guid, r.Codigo, r.EsGlobal, string.Join(',', r.Permisos.Select(p => p.Codigo).Order()))),
            (await new UsuarioRepository(db).RolesAsync()).Select(r =>
                (r.Guid, r.Codigo, r.EsGlobal, string.Join(',', r.Permisos.Select(p => p.Codigo).Order()))
            )
        );
        Assert.Equal(Enum.GetValues<CodigoRol>().Order(), Roles.Select(r => r.Codigo).Order());
    }

    [Fact]
    public async Task Un_usuario_se_lee_con_todos_sus_ascendientes_y_permisos()
    {
        var grupo = await EmpresaAsync();
        var filial = await EmpresaAsync(await EmpresaAsync(grupo));
        var usuario = await bd.GuardarAsync(NuevoUsuario("u" + Id(), RolAdminEmpresa, filial.Objeto));
        await using (var db = bd.CrearContexto())
        {
            var leido = (await new UsuarioRepository(db).ObtenerAsync(usuario.Guid))!;
            Assert.True(leido.Objeto.EstaEn(grupo.ObjetoGuid));
            Assert.Equal(filial.ObjetoGuid, leido.Objeto.EmpresaMasCercana!.Guid);
            Assert.True(leido.Rol.Concede(Permiso.GestionarUsuarios));
            (await new EmpresaRepository(db).ObtenerAsync(grupo.Guid))!.Objeto.Deshabilitar();
            await db.SaveChangesAsync();
        }
        await using var otra = bd.CrearContexto();
        Assert.False((await new UsuarioRepository(otra).BuscarPorLoginAsync(usuario.NombreUsuario.Valor))!.Objeto.EstaActivo);
    }

    [Fact]
    public async Task Un_usuario_recien_leido_se_puede_cambiar_de_empresa()
    {
        var destino = await EmpresaAsync();
        var usuario = await bd.GuardarAsync(NuevoUsuario("u" + Id(), en: (await EmpresaAsync()).Objeto));
        await using (var db = bd.CrearContexto())
        {
            var leido = (await new UsuarioRepository(db).ObtenerAsync(usuario.Guid))!;
            Assert.Throws<DominioException>(() => leido.AsignarA(leido.Objeto)); // Su tipo dice de qué no puede colgar.
            leido.AsignarA((await new EmpresaRepository(db).ObtenerAsync(destino.Guid))!.Objeto);
            await db.SaveChangesAsync();
        }
        await using var otra = bd.CrearContexto();
        Assert.Equal(destino.ObjetoGuid, (await new UsuarioRepository(otra).ObtenerAsync(usuario.Guid))!.Objeto.EmpresaMasCercana!.Guid);
    }

    [Fact]
    public async Task Las_listas_se_limitan_a_unas_ramas()
    {
        var (una, otra) = (await EmpresaAsync(), await EmpresaAsync());
        var hija = await EmpresaAsync(una);
        var (dentro, fuera) = (
            await bd.GuardarAsync(NuevoUsuario("u" + Id(), en: hija.Objeto)),
            await bd.GuardarAsync(NuevoUsuario("u" + Id(), en: otra.Objeto))
        );
        await using var db = bd.CrearContexto();
        var (usuarios, empresas) = (new UsuarioRepository(db), new EmpresaRepository(db));
        Assert.Equal([dentro.Guid], (await usuarios.ListarAsync(null, 50, [una.ObjetoGuid])).Select(u => u.Guid));
        Assert.Equal([dentro.Guid], (await usuarios.ListarAsync("u", 50, [una.ObjetoGuid])).Select(u => u.Guid));
        Assert.Empty(await usuarios.ListarAsync(fuera.NombreUsuario.Valor, 50, [una.ObjetoGuid]));
        Assert.Equal(2, (await usuarios.ListarAsync(null, 50, [una.ObjetoGuid, otra.ObjetoGuid])).Count);
        Assert.Empty(await usuarios.ListarAsync(null, 50, []));
        Assert.Equal(new[] { una.Guid, hija.Guid }.Order(), (await empresas.ListarAsync([una.ObjetoGuid])).Select(e => e.Guid).Order());
        Assert.True((await empresas.ListarAsync()).Count >= 3);
    }

    [Fact]
    public async Task Dos_movimientos_simultaneos_no_cierran_un_ciclo()
    {
        for (var i = 0; i < 5; i++)
        {
            var (a, b) = (await EmpresaAsync(), await EmpresaAsync());
            async Task<bool> MoverAsync(Guid que, Guid bajo)
            {
                await using var db = bd.CrearContexto();
                var empresas = new EmpresaRepository(db);
                await empresas.ObtenerAsync(bajo); // Lectura anterior al bloqueo: no debe servir para decidir.
                await using var bloqueo = await new ObjetoRepository(db).BloquearArbolAsync();
                var (empresa, matriz) = (await empresas.ObtenerAsync(que), await empresas.ObtenerAsync(bajo));
                await Task.Delay(20);
                try
                {
                    empresa!.CambiarMatriz(matriz);
                }
                catch (DominioException)
                {
                    return false;
                }
                await empresas.GuardarAsync();
                return true;
            }
            Assert.Single(await Task.WhenAll(MoverAsync(a.Guid, b.Guid), MoverAsync(b.Guid, a.Guid)), x => x);
        }
    }

    [Fact]
    public async Task No_se_borra_un_objeto_con_hijos_ni_se_repite_un_identificador_fiscal()
    {
        var fiscal = Id().ToUpperInvariant();
        var matriz = await EmpresaAsync(fiscal: fiscal);
        await EmpresaAsync(matriz);
        await using var db = bd.CrearContexto();
        await Assert.ThrowsAsync<MySqlException>(() => db.Objetos.Where(o => o.Guid == matriz.ObjetoGuid).ExecuteDeleteAsync());

        var empresas = new EmpresaRepository(db);
        empresas.Agregar(
            new Empresa(
                await new ObjetoRepository(db).TipoAsync(TiposObjeto.Empresa),
                "Otra",
                IdentificadorFiscal.Crear(fiscal.ToLowerInvariant())
            )
        );
        await Assert.ThrowsAsync<IdentificadorFiscalDuplicadoException>(() => empresas.GuardarAsync());
    }

    [Fact]
    public async Task Owner_queda_nulo_al_borrar_al_usuario()
    {
        var owner = await bd.GuardarAsync(NuevoUsuario("u" + Id()));
        var recurso = await bd.GuardarAsync(new Objeto(TipoRecurso, "Pantalla", (await EmpresaAsync()).Objeto, ownerGuid: owner.Guid));
        await using var db = bd.CrearContexto();
        await db.Usuarios.Where(u => u.Guid == owner.Guid).ExecuteDeleteAsync();
        Assert.Null((await db.Objetos.AsNoTracking().SingleAsync(o => o.Guid == recurso.Guid)).OwnerGuid);
    }

    [Fact]
    public async Task Una_aplicacion_esta_disponible_solo_para_las_empresas_que_la_tienen_vigente()
    {
        var (cliente, ahora) = ("app-" + Id(), DateTime.UtcNow);
        var (matriz, caducada) = (await EmpresaAsync(), await EmpresaAsync());
        var filial = await EmpresaAsync(matriz);
        await using var db = bd.CrearContexto();
        await db.Database.ExecuteSqlAsync($"INSERT INTO OpenIddictApplications (Id, ClientId) VALUES ({cliente}, {cliente})");
        var repo = new AplicacionRepository(db);
        await repo.RegistrarAsync(cliente, "Una");
        await repo.RegistrarAsync(cliente, "CRM");
        var aplicacion = (await repo.BuscarAsync(cliente))!;
        Assert.Equal("CRM", aplicacion.Nombre);
        repo.Asignar(new(matriz.Guid, aplicacion.Guid, ahora.AddDays(-2)));
        repo.Asignar(new(caducada.Guid, aplicacion.Guid, ahora.AddDays(-2), ahora.AddDays(-1)));
        await db.SaveChangesAsync();

        Task<bool> DisponibleAsync(Empresa e) => repo.EstaDisponibleAsync(e.Guid, cliente, ahora);
        Assert.Equal((true, false, false), (await DisponibleAsync(matriz), await DisponibleAsync(filial), await DisponibleAsync(caducada)));
        Assert.Equal(cliente, Assert.Single(await repo.DisponiblesAsync(matriz.Guid, ahora)).ClientId);
        aplicacion.Deshabilitar();
        await db.SaveChangesAsync();
        Assert.False(await DisponibleAsync(matriz));
        await db.Database.ExecuteSqlAsync($"DELETE FROM OpenIddictApplications WHERE ClientId = {cliente}");
        Assert.Empty(await repo.AsignacionesAsync(matriz.Guid));
    }

    [Fact]
    public async Task Identidades_y_tokens_de_otro_SSO()
    {
        var (matriz, issuer, ahora) = (await EmpresaAsync(), $"https://{Id()}.example.com", DateTime.UtcNow);
        var usuario = await bd.GuardarAsync(NuevoUsuario("u" + Id(), en: (await EmpresaAsync(matriz)).Objeto));
        var proveedor = await bd.GuardarAsync(new ProveedorSso(TipoProveedor, "Entra", issuer, "core", matriz.Objeto));
        var identidad = await bd.GuardarAsync(new IdentidadSso(usuario.Objeto, proveedor, "Ab", ahora));
        await bd.GuardarAsync(new TokenSso(identidad, TipoTokenSso.Acceso, issuer + "-token", ahora.AddMinutes(-1), ahora.AddHours(1)));
        await bd.GuardarAsync(new IdentidadSso(matriz.Objeto, proveedor, "ab", ahora)); // El sub distingue mayúsculas; una empresa también puede tener identidad.
        await Assert.ThrowsAsync<DbUpdateException>(() => bd.GuardarAsync(new IdentidadSso(matriz.Objeto, proveedor, "Ab", ahora)));

        await using var db = bd.CrearContexto();
        var repo = new ProveedorSsoRepository(db);
        Assert.Equal(usuario.ObjetoGuid, (await repo.BuscarIdentidadAsync(issuer, "Ab"))!.ObjetoGuid);
        Assert.Null(await repo.BuscarIdentidadAsync(issuer, "AB"));
        var token = (await repo.BuscarTokenAsync(Secretos.Hash(issuer + "-token")))!;
        Assert.True(token.EsValido(ahora));
        Assert.Single(await repo.IdentidadesAsync(usuario.ObjetoGuid));
        (await repo.BuscarAsync(issuer))!.Objeto.Deshabilitar();
        Assert.False(token.EsValido(ahora));
    }

    [Fact]
    public async Task Los_accesos_se_leen_con_su_rol_y_desaparecen_con_el_usuario()
    {
        var empresa = await EmpresaAsync();
        var usuario = await bd.GuardarAsync(NuevoUsuario("u" + Id()));
        await bd.GuardarAsync(new Acceso(usuario.Guid, empresa.Objeto, RolAdminEmpresa, DateTime.UtcNow));
        await using var db = bd.CrearContexto();
        var repo = new AccesoRepository(db);
        Assert.True(Assert.Single(await repo.DeUsuarioAsync(usuario.Guid)).Rol.Concede(Permiso.VerEmpresas));
        await db.Usuarios.Where(u => u.Guid == usuario.Guid).ExecuteDeleteAsync();
        Assert.Empty(await repo.DeUsuarioAsync(usuario.Guid));
    }

    [Fact]
    public async Task Al_actualizar_una_base_con_datos_nadie_pierde_su_empresa_su_rol_ni_sus_aplicaciones()
    {
        var cadena = new MySqlConnectionStringBuilder(bd.Cadena) { Database = "sso_test_" + Guid.NewGuid().ToString("N"), Pooling = false };
        await using var db = MySqlFixture.CrearContexto(cadena.ConnectionString);
        await using (var root = new MySqlConnection(bd.Cadena))
        {
            await root.OpenAsync();
            await new MySqlCommand($"CREATE DATABASE `{cadena.Database}`", root).ExecuteNonQueryAsync();
        }
        try
        {
            var anteriores = DeployChanges
                .To.MySqlDatabase(cadena.ConnectionString)
                .WithScriptsEmbeddedInAssembly(typeof(DataBaseInitializer).Assembly, n =>
                    n.EndsWith(".sql") && string.CompareOrdinal(n.Split("Scripts.")[1], "009") < 0
                )
                .Build()
                .PerformUpgrade();
            Assert.True(anteriores.Successful);
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO objetos (Id, Guid, Tipo, Empresa, Sistema, Enabled, Validated, FechaCreado, FechaModificado) VALUES
                  (1, UUID(), 1, 'SSO', 'SSO', 1, 1, NOW(), NOW()), (2, UUID(), 1, 'Acme', 'SSO', 1, 1, NOW(), NOW()), (3, UUID(), 1, 'ACME ', 'SSO', 0, 1, NOW(), NOW()),
                  (4, UUID(), 1, 'Ajena', 'SSO', 1, 0, NOW(), NOW()), (5, UUID(), 3, 'Acme', 'Pantalla', 1, 0, NOW(), NOW());
                INSERT INTO usuarios (Guid, NombreUsuario, Email, PasswordHash, PasswordInicio, PasswordFin, ObjectId, RolId, Verificado, SecurityStamp, FechaCreado, FechaModificado)
                  SELECT UUID(), CONCAT('u', Id), CONCAT('u', Id, '@example.com'), 'h', '2026-01-01', '2036-01-01', Id, IF(Id = 1, 1, 2), Id <> 4, UUID(), NOW(), NOW() FROM objetos WHERE Tipo = 1;
                UPDATE objetos SET OwnerGuid = (SELECT Guid FROM usuarios WHERE ObjectId = 2) WHERE Id = 5;
                INSERT INTO OpenIddictApplications (Id, ClientId, DisplayName) VALUES ('1', 'web', 'Web'), ('2', 'crm', NULL);
                """
            );
            Assert.Equal(2, new DataBaseInitializer(cadena.ConnectionString).Aplicar().Count);

            var usuarios = new UsuarioRepository(db);
            var (admin, activo, deshabilitado, pendiente) = (
                (await usuarios.BuscarPorLoginAsync("u1"))!,
                (await usuarios.BuscarPorLoginAsync("u2"))!,
                (await usuarios.BuscarPorLoginAsync("u3"))!,
                (await usuarios.BuscarPorLoginAsync("u4"))!
            );
            Assert.Equal((CodigoRol.Admin, CodigoRol.Usuario), (admin.Rol.Codigo, activo.Rol.Codigo));
            Assert.True(admin.Rol.Concede(Permiso.GestionarSso));
            Assert.Equal(["SSO", "Acme"], new[] { admin, activo }.Select(u => u.Objeto.EmpresaMasCercana!.Nombre));
            Assert.Equal(activo.Objeto.PadreGuid, deshabilitado.Objeto.PadreGuid); // Se comparan sin mayúsculas ni espacios finales.
            Assert.Equal(
                (ResultadoAcceso.Permitido, ResultadoAcceso.ObjetoDeshabilitado),
                (activo.ComprobarAcceso(DateTime.UtcNow), deshabilitado.ComprobarAcceso(DateTime.UtcNow))
            );
            Assert.Equal((null, "Ajena"), (pendiente.Objeto.PadreGuid, pendiente.EmpresaSolicitada)); // Sin verificar, solo es lo que él dijo.

            var empresas = await new EmpresaRepository(db).ListarAsync();
            Assert.Equal(["Acme", "SSO"], empresas.Select(e => e.RazonSocial).Order());
            foreach (var empresa in empresas)
                Assert.Equal(
                    ["crm", "web"],
                    (await new AplicacionRepository(db).DisponiblesAsync(empresa.Guid, DateTime.UtcNow.AddMinutes(1)))
                        .Select(a => a.ClientId!)
                        .Order()
                );
            var recurso = await db.Objetos.SingleAsync(o => o.TipoGuid == TiposObjeto.Recurso);
            Assert.Equal((activo.Objeto.PadreGuid, "Pantalla", activo.Guid), (recurso.PadreGuid, recurso.Nombre, recurso.OwnerGuid));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}

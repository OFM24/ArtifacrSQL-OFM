using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Artifact.Sso.MySql.Migrations;
using Artifact.Sso.MySql.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MySqlConnector;
using Sso.Domain;
using Sso.Domain.Organizacion;
using Sso.Domain.Puertos;
using Sso.Domain.Tests;

namespace Artifact.Sso.MySql.Tests;

public class BaseDatosTests(MySqlFixture bd) : IClassFixture<MySqlFixture>
{
    private static Usuario Nuevo() => Catalogo.NuevoUsuario("u" + Guid.NewGuid().ToString("N")[..12]);

    private Task<Usuario> GuardarAsync(Usuario usuario) => bd.GuardarAsync(usuario);

    [Fact]
    public void Scripts_se_aplican_en_orden_y_una_sola_vez()
    {
        Assert.Equal(
            ["001", "002", "003", "004", "005", "006", "007", "008", "009", "010"],
            bd.ScriptsAplicados.Select(s => s.Split("Scripts.")[1][..3])
        );
        Assert.Empty(new DataBaseInitializer(bd.Cadena).Aplicar());
    }

    [Fact]
    public async Task Esquema_coincide_con_el_modelo_de_EF()
    {
        await using var db = bd.CrearContexto();
        await using var conexion = new MySqlConnection(bd.Cadena);
        await conexion.OpenAsync();
        var columnas = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        await using (
            var cmd = new MySqlCommand(
                "SELECT CONCAT(TABLE_NAME,'.',COLUMN_NAME), IS_NULLABLE='YES' FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE()",
                conexion
            )
        )
        await using (var lector = await cmd.ExecuteReaderAsync())
            while (await lector.ReadAsync())
                columnas[lector.GetString(0)] = lector.GetInt32(1) == 1;

        var esperadas = db
            .Model.GetRelationalModel()
            .Tables.SelectMany(t => t.Columns)
            .ToDictionary(c => $"{c.Table.Name}.{c.Name}", c => c.IsNullable, StringComparer.OrdinalIgnoreCase);
        foreach (var (nombre, nulo) in esperadas)
            Assert.True(columnas.TryGetValue(nombre, out var real) && real == nulo, $"{nombre}: no existe o difiere en nulabilidad");
        Assert.Equal(
            esperadas.Count,
            columnas.Keys.Count(k => k.Split('.')[0].ToLowerInvariant() is not ("schemaversions" or "auditoria_login"))
        );
    }

    [Fact]
    public async Task Usuario_se_guarda_con_su_objeto_y_fechas_UTC()
    {
        var usuario = await GuardarAsync(Nuevo());
        await using var db = bd.CrearContexto();
        var leido = await new UsuarioRepository(db).BuscarPorLoginAsync(usuario.Email.Valor.ToUpperInvariant());
        Assert.NotNull(leido);
        Assert.Equal(leido.Objeto.Guid, leido.ObjetoGuid);
        Assert.Equal(CodigoRol.Usuario, leido.Rol.Codigo);
        Assert.Equal(DateTimeKind.Utc, leido.PasswordFin.Kind);
        Assert.InRange(leido.FechaCreado, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
        Assert.NotNull(await new ObjetoRepository(db).ObtenerAsync(leido.Objeto.Guid));
    }

    [Theory]
    [InlineData("nombre")]
    [InlineData("email")]
    [InlineData("objeto compartido")]
    public async Task Duplicados_se_rechazan(string caso)
    {
        var primero = await GuardarAsync(Nuevo());
        var segundo = Nuevo();
        switch (caso)
        {
            case "nombre":
                segundo.Con(nameof(Usuario.NombreUsuario), primero.NombreUsuario);
                break;
            case "email":
                segundo.Con(nameof(Usuario.Email), primero.Email);
                break;
            default:
                segundo.Con(nameof(Usuario.Objeto), null).Con(nameof(Usuario.ObjetoGuid), primero.ObjetoGuid);
                break;
        }
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => GuardarAsync(segundo));
        Assert.Equal(MySqlErrorCode.DuplicateKeyEntry, Assert.IsType<MySqlException>(error.InnerException).ErrorCode);

        await using var db = bd.CrearContexto();
        db.AttachRange(segundo.Rol, segundo.Objeto?.Tipo ?? Catalogo.TipoUsuario);
        var repo = new UsuarioRepository(db);
        repo.Agregar(segundo);
        await Assert.ThrowsAsync<UsuarioDuplicadoException>(() => repo.GuardarAsync()); // El adaptador no deja salir errores de MySQL.
    }

    [Fact]
    public async Task Fallos_concurrentes_bloquean_al_llegar_al_maximo()
    {
        var usuario = await GuardarAsync(Nuevo());
        var hasta = DateTime.UtcNow.AddMinutes(15);
        async Task Fallar()
        {
            await using var db = bd.CrearContexto();
            await new UsuarioRepository(db).RegistrarFalloAsync(usuario.Guid, 5, hasta);
        }
        async Task<Usuario> Leer()
        {
            await using var db = bd.CrearContexto();
            return (await new UsuarioRepository(db).ObtenerAsync(usuario.Guid))!;
        }

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Fallar()));
        var leido = await Leer();
        Assert.Equal((4, null), (leido.IntentosFallidos, leido.BloqueadoHasta));
        await Fallar();
        leido = await Leer();
        Assert.Equal(0, leido.IntentosFallidos);
        Assert.Equal(hasta, leido.BloqueadoHasta!.Value, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task Paso_TOTP_y_codigo_de_recuperacion_se_consumen_una_sola_vez_en_paralelo()
    {
        var usuario = await GuardarAsync(Nuevo());
        await using (var db = bd.CrearContexto())
        {
            var repo = new SeguridadRepository(db);
            await repo.ReemplazarCodigosAsync(usuario.Guid, ["a", "b"]);
            await repo.GuardarAsync();
        }
        async Task<int> ExitosAsync(Func<SeguridadRepository, Task<bool>> accion) =>
            (
                await Task.WhenAll(
                    Enumerable
                        .Range(0, 8)
                        .Select(async _ =>
                        {
                            await using var db = bd.CrearContexto();
                            return await accion(new SeguridadRepository(db));
                        })
                )
            ).Count(x => x);

        Assert.Equal(1, await ExitosAsync(r => r.ConsumirPasoTotpAsync(usuario.Guid, 100)));
        Assert.Equal(0, await ExitosAsync(r => r.ConsumirPasoTotpAsync(usuario.Guid, 99)));
        Assert.Equal(1, await ExitosAsync(r => r.ConsumirCodigoRecuperacionAsync(usuario.Guid, "a", DateTime.UtcNow)));
        await using var final = bd.CrearContexto();
        Assert.Equal(1, await new SeguridadRepository(final).CodigosDisponiblesAsync(usuario.Guid));
    }

    [Fact]
    public async Task Origen_conocido_por_dispositivo_o_red_y_cierre_de_sesiones()
    {
        var usuario = await GuardarAsync(Nuevo());
        await using var db = bd.CrearContexto();
        var repo = new SeguridadRepository(db);
        var dispositivo = Guid.NewGuid();
        Assert.Equal((false, false), await repo.ComprobarOrigenAsync(usuario.Guid, dispositivo, "10.0.0.0/24"));

        SesionUsuario Sesion() =>
            SesionUsuario.Abrir(usuario.Guid, new(TipoSesion.Web, null, null, "10.0.0.0/24", null, dispositivo), false, DateTime.UtcNow);
        var (una, otra) = (Sesion(), Sesion());
        repo.Agregar(una);
        repo.Agregar(otra);
        await repo.GuardarAsync();
        Assert.Equal((true, true), await repo.ComprobarOrigenAsync(usuario.Guid, dispositivo, "10.9.9.0/24"));
        Assert.Equal((true, true), await repo.ComprobarOrigenAsync(usuario.Guid, null, "10.0.0.0/24"));
        Assert.Equal((true, false), await repo.ComprobarOrigenAsync(usuario.Guid, null, null));

        Assert.False(await repo.CerrarSesionAsync(una.Guid, Guid.NewGuid(), DateTime.UtcNow)); // Otro usuario no puede cerrarla.
        Assert.Equal(1, await repo.CerrarSesionesAsync(usuario.Guid, DateTime.UtcNow, excepto: una.Guid));
        Assert.Equal(una.Guid, Assert.Single(await repo.SesionesActivasAsync(usuario.Guid, DateTime.UtcNow)).Guid);
    }

    [Fact]
    public async Task Tokens_se_buscan_por_hash_y_se_limpian_los_antiguos()
    {
        var usuario = await GuardarAsync(Nuevo());
        await using var db = bd.CrearContexto();
        var repo = new TokenRepository(db);
        var (vigente, valor) = TokenLargaDuracion.Emitir(usuario.Guid, "a", "api", 6, DateTime.UtcNow);
        var (antiguo, _) = TokenLargaDuracion.Emitir(usuario.Guid, "b", "api", 1, DateTime.UtcNow.AddMonths(-9));
        repo.Agregar(vigente);
        repo.Agregar(antiguo);
        await db.SaveChangesAsync();
        Assert.Equal(vigente.Guid, (await repo.BuscarPorHashAsync(Secretos.Hash(valor)))!.Guid);
        Assert.Equal(vigente.Guid, Assert.Single(await repo.VigentesAsync(usuario.Guid, DateTime.UtcNow)).Guid);
        Assert.Equal(1, await repo.BorrarAnterioresAsync(DateTime.UtcNow.AddDays(-180)));
        Assert.False(await repo.RevocarAsync(vigente.Guid, Guid.NewGuid(), DateTime.UtcNow));
        Assert.True(await repo.RevocarAsync(vigente.Guid, usuario.Guid, DateTime.UtcNow));
        Assert.Empty(await repo.VigentesAsync(usuario.Guid, DateTime.UtcNow));
    }

    [Fact]
    public async Task EnExclusiva_no_solapa_instancias()
    {
        int dentro = 0,
            maximo = 0;
        await Task.WhenAll(
            Enumerable
                .Range(0, 4)
                .Select(_ =>
                    new DataBaseInitializer(bd.Cadena).EnExclusivaAsync(async () =>
                    {
                        maximo = Math.Max(maximo, Interlocked.Increment(ref dentro));
                        await Task.Delay(50);
                        Interlocked.Decrement(ref dentro);
                    })
                )
        );
        Assert.Equal(1, maximo);
    }

    [Fact]
    public async Task ApiSecret_se_busca_por_hash_y_respeta_la_caducidad()
    {
        var (vigente, caducado) = (Nuevo(), Nuevo());
        var secretoVigente = vigente.RotarApiSecret(DateTime.UtcNow.AddDays(1));
        var secretoCaducado = caducado.RotarApiSecret(DateTime.UtcNow.AddDays(-1));
        await GuardarAsync(vigente);
        await GuardarAsync(caducado);
        await using var db = bd.CrearContexto();
        var repo = new UsuarioRepository(db);
        Assert.Equal(vigente.Guid, (await repo.BuscarPorApiSecretAsync(secretoVigente, DateTime.UtcNow))?.Guid);
        Assert.Null(await repo.BuscarPorApiSecretAsync(secretoCaducado, DateTime.UtcNow));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Las_migraciones_funcionan_con_un_usuario_limitado_a_su_base(bool existe)
    {
        var id = Guid.NewGuid().ToString("N")[..12];
        var (nombre, password) = ("sso_lim_" + id, Guid.NewGuid().ToString());
        await using var root = new MySqlConnection(bd.Cadena);
        await root.OpenAsync();
        async Task EjecutarAsync(string sql)
        {
            await using var orden = new MySqlCommand(sql, root);
            await orden.ExecuteNonQueryAsync();
        }
        try
        {
            if (existe)
                await EjecutarAsync($"CREATE DATABASE {nombre}");
            await EjecutarAsync($"CREATE USER '{nombre}'@'%' IDENTIFIED BY '{password}'");
            await EjecutarAsync($"GRANT ALL ON {nombre}.* TO '{nombre}'@'%'");
            var cadena = new MySqlConnectionStringBuilder(bd.Cadena)
            {
                UserID = nombre,
                Password = password,
                Database = nombre,
                Pooling = false,
            };
            var limitado = new DataBaseInitializer(cadena.ConnectionString);
            Assert.Equal(bd.ScriptsAplicados.Count, limitado.Aplicar().Count); // Aunque no pueda crear los triggers de la auditoría.
        }
        finally
        {
            await EjecutarAsync($"DROP DATABASE IF EXISTS {nombre}");
            await EjecutarAsync($"DROP USER IF EXISTS '{nombre}'@'%'");
        }
    }

    [Fact]
    public async Task El_health_check_falla_en_segundos_si_MySQL_no_responde()
    {
        async Task<HealthStatus> EstadoAsync(string cadena)
        {
            var cfg = new ConfigurationBuilder().AddInMemoryCollection([new("ConnectionStrings:SsoConnection", cadena)]).Build();
            await using var servicios = new ServiceCollection().AddLogging().AddSsoMySql(cfg).BuildServiceProvider();
            return (await servicios.GetRequiredService<HealthCheckService>().CheckHealthAsync()).Status;
        }
        Assert.Equal(HealthStatus.Healthy, await EstadoAsync(bd.Cadena));

        // Acepta la conexión pero nunca contesta: el peor caso.
        using var mudo = new TcpListener(IPAddress.Loopback, 0);
        mudo.Start();
        var reloj = Stopwatch.StartNew();
        Assert.Equal(
            HealthStatus.Unhealthy,
            await EstadoAsync($"Server=127.0.0.1;Port={((IPEndPoint)mudo.LocalEndpoint).Port};User ID=x;Database=x")
        );
        Assert.InRange(reloj.Elapsed.TotalSeconds, 0, 8);
    }

    private sealed class SelloDePrueba : ISelloAuditoria
    {
        public string Sellar(string contenido) => Secretos.Hash("clave" + contenido);
    }

    [Fact]
    public async Task La_auditoria_encadena_en_paralelo_y_no_se_puede_alterar_sin_que_se_note()
    {
        await Task.WhenAll(
            Enumerable
                .Range(0, 20)
                .Select(async i =>
                {
                    await using var db = bd.CrearContexto();
                    await new AuditoriaRepository(db, new SelloDePrueba()).RegistrarAsync(
                        new(TipoEvento.Acceso, Guid.NewGuid(), DateTime.UtcNow, "10.0.0.1", "ñ 😀", $"n.º {i}", ResultadoAcceso.Permitido)
                    );
                })
        );
        await using var db = bd.CrearContexto();
        var repo = new AuditoriaRepository(db, new SelloDePrueba());
        Assert.Equal(Enumerable.Range(1, 20).Select(i => (long)i), (await repo.UltimosAsync(null, 50)).Select(e => e.Id).Order());
        Assert.Null(await repo.BuscarAlteracionAsync());

        // MySQL lo impide...
        Assert.True(await new DataBaseInitializer(bd.Cadena).AuditoriaProtegidaAsync());
        await Assert.ThrowsAsync<MySqlException>(() => db.Database.ExecuteSqlRawAsync("UPDATE auditoria SET Ip = 'x' WHERE Id = 7"));
        await Assert.ThrowsAsync<MySqlException>(() => db.Database.ExecuteSqlRawAsync("DELETE FROM auditoria WHERE Id = 7"));
        // ...y si alguien con permisos quita la protección, la cadena lo delata.
        await db.Database.ExecuteSqlRawAsync(
            "DROP TRIGGER auditoria_sin_update; DROP TRIGGER auditoria_sin_delete; DELETE FROM auditoria WHERE Id = 20"
        );
        Assert.Equal(20, await repo.BuscarAlteracionAsync());
        await db.Database.ExecuteSqlRawAsync("UPDATE auditoria SET Ip = '10.0.0.2' WHERE Id = 12");
        Assert.Equal(12, await repo.BuscarAlteracionAsync());
        await db.Database.ExecuteSqlRawAsync("DELETE FROM auditoria WHERE Id = 7");
        Assert.Equal(7, await repo.BuscarAlteracionAsync());
    }

    private async Task CrearClienteAsync(string id)
    {
        await using var db = bd.CrearContexto();
        await db.Database.ExecuteSqlAsync($"INSERT INTO OpenIddictApplications (Id, ClientId) VALUES ({id}, {id})");
    }

    [Fact]
    public async Task Roles_por_aplicacion_se_asignan_y_desaparecen_con_ella()
    {
        await CrearClienteAsync("crm");
        await CrearClienteAsync("web");
        var usuario = await GuardarAsync(Nuevo());
        await using var db = bd.CrearContexto();
        var repo = new RolRepository(db);
        var (editor, lector, ajeno) = (
            new RolAplicacion("crm", "editor"),
            new RolAplicacion("crm", "lector"),
            new RolAplicacion("web", "editor")
        );
        foreach (var rol in new[] { editor, lector, ajeno })
            Assert.True(await repo.CrearAsync(rol));
        Assert.False(await repo.CrearAsync(new RolAplicacion("crm", "Editor")));
        Assert.False(await repo.CrearAsync(new RolAplicacion("no-existe", "editor")));

        await repo.EstablecerAsync(usuario.Guid, [editor.Guid, ajeno.Guid]);
        await repo.EstablecerAsync(usuario.Guid, [lector.Guid, ajeno.Guid]);
        Assert.Equal(["lector"], (await repo.DeUsuarioAsync(usuario.Guid, "crm")).Select(r => r.Nombre));
        await db.Database.ExecuteSqlRawAsync("DELETE FROM OpenIddictApplications WHERE ClientId = 'crm'");
        Assert.Equal(["web"], (await repo.DeUsuarioAsync(usuario.Guid)).Select(r => r.ClienteId));
    }

    [Fact]
    public async Task Un_aviso_de_cierre_lo_envia_una_sola_instancia()
    {
        await CrearClienteAsync("avisada");
        var usuario = await GuardarAsync(Nuevo());
        await using var db = bd.CrearContexto();
        var sesion = SesionUsuario.Abrir(usuario.Guid, new(TipoSesion.Web, null, null, null, null, null), false, DateTime.UtcNow);
        db.Add(sesion);
        await db.SaveChangesAsync();
        var repo = new AvisoCierreRepository(db);
        await repo.RegistrarParticipanteAsync(sesion.Guid, "avisada");
        await repo.RegistrarParticipanteAsync(sesion.Guid, "avisada");
        Assert.Empty(await repo.PendientesAsync(5, 10, DateTime.UtcNow)); // Sigue abierta.
        await new SeguridadRepository(db).CerrarSesionAsync(sesion.Guid, usuario.Guid, DateTime.UtcNow);
        var aviso = Assert.Single(await repo.PendientesAsync(5, 10, DateTime.UtcNow));

        var reservas = await Task.WhenAll(
            Enumerable
                .Range(0, 5)
                .Select(async _ =>
                {
                    await using var otra = bd.CrearContexto();
                    return await new AvisoCierreRepository(otra).ReservarAsync(aviso, DateTime.UtcNow.AddMinutes(-1));
                })
        );
        Assert.Equal(1, reservas.Count(r => r));
        Assert.Equal(1, Assert.Single(await repo.PendientesAsync(5, 10, DateTime.UtcNow)).Intentos); // Pasado el plazo, se reintenta.
        await repo.CompletarAsync(aviso, DateTime.UtcNow);
        Assert.Empty(await repo.PendientesAsync(5, 10, DateTime.UtcNow));
    }

    [Fact]
    public async Task Una_passkey_con_el_contador_repetido_se_rechaza()
    {
        var usuario = await GuardarAsync(Nuevo());
        await using var db = bd.CrearContexto();
        var repo = new PasskeyRepository(db);
        repo.Agregar(new Passkey(usuario.Guid, "llave", [1, 2, 3], [4], 5, DateTime.UtcNow));
        repo.Agregar(new Passkey(usuario.Guid, "móvil", [1, 2, 4], [4], 0, DateTime.UtcNow));
        await db.SaveChangesAsync();
        var (llave, movil) = ((await repo.BuscarAsync([1, 2, 3]))!, (await repo.BuscarAsync([1, 2, 4]))!);
        Assert.True(await repo.RegistrarUsoAsync(llave.Guid, 6, DateTime.UtcNow));
        Assert.False(await repo.RegistrarUsoAsync(llave.Guid, 6, DateTime.UtcNow));
        Assert.True(await repo.RegistrarUsoAsync(movil.Guid, 0, DateTime.UtcNow)); // Los que no cuentan envían siempre 0.
        Assert.True(await repo.RegistrarUsoAsync(movil.Guid, 0, DateTime.UtcNow));
        Assert.False(await repo.BorrarAsync(llave.Guid, Guid.NewGuid()));
        Assert.Equal(2, await repo.BorrarTodasAsync(usuario.Guid));
    }

    [Fact]
    public async Task Buscar_usuarios_trata_los_comodines_como_texto()
    {
        var usuario = await GuardarAsync(Nuevo());
        await using var db = bd.CrearContexto();
        var repo = new UsuarioRepository(db);
        Assert.Equal(usuario.Guid, Assert.Single(await repo.ListarAsync(usuario.NombreUsuario.Valor[..10], 50)).Guid);
        Assert.Empty(await repo.ListarAsync("%", 50));
        Assert.Empty(await repo.ListarAsync("_", 50));
        Assert.NotEmpty(await repo.ListarAsync(null, 50));
    }
}

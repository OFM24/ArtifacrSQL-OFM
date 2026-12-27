using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using System.Net.Sockets;
using System.Net;
using System.Diagnostics;
using Artifact.Sso.MySql.Migrations;
using Artifact.Sso.MySql.Repositories;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Sso.Domain;
using Sso.Domain.Tests;

namespace Artifact.Sso.MySql.Tests;

public class BaseDatosTests(MySqlFixture bd) : IClassFixture<MySqlFixture>
{
    private static Usuario Nuevo()
    {
        var nombre = "u" + Guid.NewGuid().ToString("N")[..12];
        var usuario = Usuario.Registrar(NombreUsuario.Crear(nombre), Email.Crear(nombre + "@example.com"), "Acme");
        usuario.EstablecerPassword("hash", DateTime.UtcNow, TimeSpan.FromDays(1));
        return usuario;
    }

    private async Task<Usuario> GuardarAsync(Usuario usuario)
    {
        await using var db = bd.CrearContexto();
        db.Add(usuario);
        await db.SaveChangesAsync();
        return usuario;
    }

    [Fact]
    public void Scripts_se_aplican_en_orden_y_una_sola_vez()
    {
        Assert.Equal(["001", "002", "003", "004", "005", "006", "007"], bd.ScriptsAplicados.Select(s => s.Split("Scripts.")[1][..3]));
        Assert.Empty(new DataBaseInitializer(bd.Cadena).Aplicar());
    }

    [Fact]
    public async Task Esquema_coincide_con_el_modelo_de_EF()
    {
        await using var db = bd.CrearContexto();
        await using var conexion = new MySqlConnection(bd.Cadena);
        await conexion.OpenAsync();
        var columnas = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        await using (var cmd = new MySqlCommand("SELECT CONCAT(TABLE_NAME,'.',COLUMN_NAME), IS_NULLABLE='YES' FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE()", conexion))
        await using (var lector = await cmd.ExecuteReaderAsync())
            while (await lector.ReadAsync()) columnas[lector.GetString(0)] = lector.GetInt32(1) == 1;

        var esperadas = db.Model.GetRelationalModel().Tables.SelectMany(t => t.Columns)
            .ToDictionary(c => $"{c.Table.Name}.{c.Name}", c => c.IsNullable, StringComparer.OrdinalIgnoreCase);
        foreach (var (nombre, nulo) in esperadas)
            Assert.True(columnas.TryGetValue(nombre, out var real) && real == nulo, $"{nombre}: no existe o difiere en nulabilidad");
        Assert.Equal(esperadas.Count, columnas.Keys.Count(k => !k.StartsWith("schemaversions.", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public async Task Usuario_se_guarda_con_su_objeto_y_fechas_UTC()
    {
        var usuario = await GuardarAsync(Nuevo());
        await using var db = bd.CrearContexto();
        var leido = await new UsuarioRepository(db).BuscarPorLoginAsync(usuario.Email.Valor.ToUpperInvariant());
        Assert.NotNull(leido);
        Assert.Equal(leido.Objeto.Id, leido.ObjectId);
        Assert.Equal(Rol.Usuario, leido.Rol.Nombre);
        Assert.Equal(DateTimeKind.Utc, leido.PasswordFin.Kind);
        Assert.InRange(leido.FechaCreado, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
        Assert.NotNull(await new ObjetoRepository(db).ObtenerAsync(leido.Objeto.Guid));
    }

    [Theory]
    [InlineData("nombre")]
    [InlineData("email")]
    [InlineData("guid de objeto")]
    [InlineData("objeto compartido")]
    public async Task Duplicados_se_rechazan(string caso)
    {
        var primero = await GuardarAsync(Nuevo());
        var segundo = Nuevo();
        switch (caso)
        {
            case "nombre": segundo.Con(nameof(Usuario.NombreUsuario), primero.NombreUsuario); break;
            case "email": segundo.Con(nameof(Usuario.Email), primero.Email); break;
            case "guid de objeto": segundo.Objeto.Con(nameof(Objeto.Guid), primero.Objeto.Guid); break;
            default: segundo.Con(nameof(Usuario.Objeto), null).Con(nameof(Usuario.ObjectId), primero.ObjectId); break;
        }
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => GuardarAsync(segundo));
        Assert.Equal(MySqlErrorCode.DuplicateKeyEntry, Assert.IsType<MySqlException>(error.InnerException).ErrorCode);

        await using var db = bd.CrearContexto();
        var repo = new UsuarioRepository(db);
        repo.Agregar(segundo);
        await Assert.ThrowsAsync<UsuarioDuplicadoException>(() => repo.GuardarAsync()); // El adaptador no deja salir errores de MySQL.
    }

    [Fact]
    public async Task Owner_referencia_a_un_usuario_y_queda_nulo_al_borrarlo()
    {
        var owner = await GuardarAsync(Nuevo());
        var objeto = new Objeto(TipoObjeto.Recurso, "Acme", "X", owner.Guid);
        await using var db = bd.CrearContexto();
        db.Add(objeto);
        await db.SaveChangesAsync();
        await db.Usuarios.Where(u => u.Guid == owner.Guid).ExecuteDeleteAsync();
        Assert.Null((await db.Objetos.AsNoTracking().SingleAsync(o => o.Id == objeto.Id)).OwnerGuid);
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
        async Task<int> ExitosAsync(Func<SeguridadRepository, Task<bool>> accion) => (await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            await using var db = bd.CrearContexto();
            return await accion(new SeguridadRepository(db));
        }))).Count(x => x);

        Assert.Equal(1, await ExitosAsync(r => r.ConsumirPasoTotpAsync(usuario.Guid, 100)));
        Assert.Equal(0, await ExitosAsync(r => r.ConsumirPasoTotpAsync(usuario.Guid, 99)));
        Assert.Equal(1, await ExitosAsync(r => r.ConsumirCodigoRecuperacionAsync(usuario.Guid, "a")));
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

        SesionUsuario Sesion() => SesionUsuario.Abrir(usuario.Guid, new(TipoSesion.Web, null, null, "10.0.0.0/24", null, dispositivo), false, DateTime.UtcNow);
        var (una, otra) = (Sesion(), Sesion());
        repo.Agregar(una);
        repo.Agregar(otra);
        await repo.GuardarAsync();
        Assert.Equal((true, true), await repo.ComprobarOrigenAsync(usuario.Guid, dispositivo, "10.9.9.0/24"));
        Assert.Equal((true, true), await repo.ComprobarOrigenAsync(usuario.Guid, null, "10.0.0.0/24"));
        Assert.Equal((true, false), await repo.ComprobarOrigenAsync(usuario.Guid, null, null));

        Assert.False(await repo.CerrarSesionAsync(una.Guid, Guid.NewGuid())); // Otro usuario no puede cerrarla.
        Assert.Equal(1, await repo.CerrarSesionesAsync(usuario.Guid, excepto: una.Guid));
        Assert.Equal(una.Guid, Assert.Single(await repo.SesionesActivasAsync(usuario.Guid)).Guid);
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
        await repo.GuardarAsync();
        Assert.Equal(vigente.Guid, (await repo.BuscarPorHashAsync(Secretos.Hash(valor)))!.Guid);
        Assert.Equal(vigente.Guid, Assert.Single(await repo.VigentesAsync(usuario.Guid)).Guid);
        Assert.Equal(1, await repo.BorrarAnterioresAsync(DateTime.UtcNow.AddDays(-180)));
        Assert.False(await repo.RevocarAsync(vigente.Guid, Guid.NewGuid()));
        Assert.True(await repo.RevocarAsync(vigente.Guid, usuario.Guid));
        Assert.Empty(await repo.VigentesAsync(usuario.Guid));
    }

    [Fact]
    public async Task EnExclusiva_no_solapa_instancias()
    {
        int dentro = 0, maximo = 0;
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => new DataBaseInitializer(bd.Cadena).EnExclusivaAsync(async () =>
        {
            maximo = Math.Max(maximo, Interlocked.Increment(ref dentro));
            await Task.Delay(50);
            Interlocked.Decrement(ref dentro);
        })));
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
        Assert.Equal(vigente.Guid, (await repo.BuscarPorApiSecretAsync(secretoVigente))?.Guid);
        Assert.Null(await repo.BuscarPorApiSecretAsync(secretoCaducado));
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
            if (existe) await EjecutarAsync($"CREATE DATABASE {nombre}");
            await EjecutarAsync($"CREATE USER '{nombre}'@'%' IDENTIFIED BY '{password}'");
            await EjecutarAsync($"GRANT ALL ON {nombre}.* TO '{nombre}'@'%'");
            var cadena = new MySqlConnectionStringBuilder(bd.Cadena) { UserID = nombre, Password = password, Database = nombre, Pooling = false };
            Assert.Equal(bd.ScriptsAplicados.Count, new DataBaseInitializer(cadena.ConnectionString).Aplicar().Count);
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
        Assert.Equal(HealthStatus.Unhealthy, await EstadoAsync($"Server=127.0.0.1;Port={((IPEndPoint)mudo.LocalEndpoint).Port};User ID=x;Database=x"));
        Assert.InRange(reloj.Elapsed.TotalSeconds, 0, 8);
    }
}

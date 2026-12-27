namespace Sso.Domain.Tests;

public class ReglasTests
{
    private static readonly DateTime Ahora = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    private static Usuario Valido()
    {
        var usuario = Usuario.Registrar(NombreUsuario.Crear("ana"), Email.Crear("ana@example.com"), "E");
        usuario.EstablecerPassword("hash", Ahora.AddDays(-1), TimeSpan.FromDays(2));
        usuario.Verificar();
        return usuario;
    }

    public static TheoryData<ResultadoAcceso, Action<Usuario>> Casos => new()
    {
        { ResultadoAcceso.Permitido, _ => { } },
        { ResultadoAcceso.Bloqueado, u => u.Bloquear() },
        { ResultadoAcceso.BloqueoTemporal, u => u.Con(nameof(u.BloqueadoHasta), Ahora.AddMinutes(1)) },
        { ResultadoAcceso.Permitido, u => u.Con(nameof(u.BloqueadoHasta), Ahora) },
        { ResultadoAcceso.ObjetoDeshabilitado, u => u.Objeto.Deshabilitar() },
        { ResultadoAcceso.NoVerificado, u => u.Con(nameof(u.Verificado), false) },
        { ResultadoAcceso.PasswordNoVigente, u => u.Con(nameof(u.PasswordInicio), Ahora.AddSeconds(1)) },
        { ResultadoAcceso.PasswordNoVigente, u => u.Con(nameof(u.PasswordFin), Ahora) },
        { ResultadoAcceso.Permitido, u => u.Con(nameof(u.PasswordInicio), Ahora) },
    };

    [Theory, MemberData(nameof(Casos), DisableDiscoveryEnumeration = true)]
    public void ComprobarAcceso_aplica_cada_regla(ResultadoAcceso esperado, Action<Usuario> cambio)
    {
        var usuario = Valido();
        cambio(usuario);
        Assert.Equal(esperado, usuario.ComprobarAcceso(Ahora));
    }

    [Fact]
    public void EstablecerPassword_fija_vigencia_e_invalida_sesiones()
    {
        var usuario = Valido();
        var sello = usuario.SecurityStamp;
        usuario.EstablecerPassword("hash", Ahora, TimeSpan.FromDays(90));
        Assert.Equal((Ahora, Ahora.AddDays(90)), (usuario.PasswordInicio, usuario.PasswordFin));
        Assert.NotEqual(sello, usuario.SecurityStamp);
        Assert.Throws<ArgumentOutOfRangeException>(() => usuario.EstablecerPassword("hash", Ahora, TimeSpan.Zero));
    }

    [Theory] // Vectores del RFC 6238, con los 6 últimos dígitos.
    [InlineData(59, "287082")]
    [InlineData(1111111109, "081804")]
    [InlineData(1234567890, "005924")]
    [InlineData(20000000000, "353130")]
    public void Totp_cumple_el_RFC_6238(long segundos, string codigo)
    {
        var secreto = System.Text.Encoding.ASCII.GetBytes("12345678901234567890");
        var momento = DateTimeOffset.FromUnixTimeSeconds(segundos);
        Assert.Equal(codigo, Totp.Codigo(secreto, Totp.Paso(momento)));
        Assert.Equal(Totp.Paso(momento), Totp.Validar(secreto, codigo, momento.AddSeconds(30)));
        Assert.Null(Totp.Validar(secreto, codigo, momento.AddSeconds(90)));
        Assert.Equal("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", Totp.Base32(secreto));
    }

    [Fact]
    public void ApiSecret_solo_conserva_el_hash()
    {
        var usuario = Valido();
        var secreto = usuario.RotarApiSecret(Ahora);
        Assert.Equal(Secretos.Hash(secreto), usuario.ApiSecretHash);
        Assert.NotEqual(secreto, usuario.RotarApiSecret(Ahora));
    }

    [Theory]
    [InlineData("  Ana@Example.COM ", "ana@example.com")]
    [InlineData("sin-arroba", null)]
    [InlineData("a@b", null)]
    [InlineData("a b@example.com", null)]
    public void Email_se_normaliza_y_valida(string texto, string? esperado)
    {
        if (esperado is null) Assert.Throws<DominioException>(() => Email.Crear(texto));
        else Assert.Equal(esperado, Email.Crear(texto).Valor);
    }

    [Theory]
    [InlineData(" ana.gil-1_x ", true)]
    [InlineData("an", false)]
    [InlineData("ana@x", false)]
    [InlineData("aña", false)]
    [InlineData("ana\n", true)] // El salto final se recorta.
    [InlineData("a\nna", false)]
    public void NombreUsuario_se_valida(string texto, bool valido)
    {
        if (valido) Assert.Equal(texto.Trim(), NombreUsuario.Crear(texto).Valor);
        else Assert.Throws<DominioException>(() => NombreUsuario.Crear(texto));
    }

    [Fact]
    public void Una_cuenta_nueva_no_puede_acceder_sin_verificar_ni_sin_password()
    {
        var usuario = Usuario.Registrar(NombreUsuario.Crear("ana"), Email.Crear("ana@example.com"), " Acme ");
        Assert.Equal(("Acme", false, false), (usuario.Objeto.Empresa, usuario.Verificado, usuario.EsAdministrador));
        Assert.Equal(ResultadoAcceso.NoVerificado, usuario.ComprobarAcceso(Ahora));
        usuario.Verificar();
        Assert.True(usuario.Objeto.Validated);
        Assert.Equal(ResultadoAcceso.PasswordNoVigente, usuario.ComprobarAcceso(Ahora));
        Assert.Throws<DominioException>(() => Usuario.Registrar(usuario.NombreUsuario, usuario.Email, "  "));
    }

    [Fact]
    public void Bloquear_invalida_sesiones_y_desbloquear_olvida_los_fallos()
    {
        var usuario = Valido().Con(nameof(Usuario.IntentosFallidos), 3).Con(nameof(Usuario.BloqueadoHasta), Ahora.AddHours(1));
        var sello = usuario.SecurityStamp;
        usuario.Bloquear();
        Assert.NotEqual(sello, usuario.SecurityStamp);
        usuario.Desbloquear();
        Assert.Equal((0, null, ResultadoAcceso.Permitido), (usuario.IntentosFallidos, usuario.BloqueadoHasta, usuario.ComprobarAcceso(Ahora)));
    }

    [Fact]
    public void Ciclo_del_segundo_factor()
    {
        var usuario = Valido();
        Assert.Throws<InvalidOperationException>(() => usuario.ActivarMfa(Ahora));
        usuario.PrepararMfa("cifrado");
        Assert.False(usuario.MfaActivo);
        usuario.ActivarMfa(Ahora);
        Assert.True(usuario.MfaActivo);
        Assert.Throws<InvalidOperationException>(() => usuario.PrepararMfa("otro")); // No se puede sustituir uno activo.
        var sello = usuario.SecurityStamp;
        usuario.RestablecerMfa();
        Assert.Equal((false, null), (usuario.MfaActivo, usuario.TotpSecreto));
        Assert.NotEqual(sello, usuario.SecurityStamp);
    }

    [Theory]
    [InlineData(TipoSesion.Web, 8)]
    [InlineData(TipoSesion.Aplicacion, 14 * 24)]
    public void La_vigencia_de_la_sesion_depende_de_su_tipo(TipoSesion tipo, int horas)
    {
        var sesion = SesionUsuario.Abrir(Guid.NewGuid(), new(tipo, null, "1.2.3.4", null, null, null), conMfa: true, Ahora);
        Assert.Equal((Ahora.AddHours(horas), true, null), (sesion.Expira, sesion.Mfa, sesion.CerradaEn));
    }
}

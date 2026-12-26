using Artifact.Sso.MySql.Entities;
using Artifact.Sso.MySql.Security;

namespace Artifact.Sso.MySql.Tests;

public class ReglasTests
{
    private static readonly DateTime Ahora = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    private static Usuario Valido() => new()
    {
        NombreUsuario = "ana", Email = "ana@example.com", Verificado = true,
        PasswordInicio = Ahora.AddDays(-1), PasswordFin = Ahora.AddDays(1),
        Objeto = new Objeto { Empresa = "E", Sistema = "S" }
    };

    public static TheoryData<ResultadoAcceso, Action<Usuario>> Casos => new()
    {
        { ResultadoAcceso.Permitido, _ => { } },
        { ResultadoAcceso.Bloqueado, u => u.Blocked = true },
        { ResultadoAcceso.BloqueoTemporal, u => u.BloqueadoHasta = Ahora.AddMinutes(1) },
        { ResultadoAcceso.Permitido, u => u.BloqueadoHasta = Ahora },
        { ResultadoAcceso.ObjetoDeshabilitado, u => u.Objeto.Enabled = false },
        { ResultadoAcceso.NoVerificado, u => u.Verificado = false },
        { ResultadoAcceso.PasswordNoVigente, u => u.PasswordInicio = Ahora.AddSeconds(1) },
        { ResultadoAcceso.PasswordNoVigente, u => u.PasswordFin = Ahora },
        { ResultadoAcceso.Permitido, u => u.PasswordInicio = Ahora },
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

    [Fact]
    public void Password_se_guarda_como_hash_con_sal()
    {
        var servicio = new PasswordService();
        var (a, b) = (servicio.Hash("una-clave-larga"), servicio.Hash("una-clave-larga"));
        Assert.NotEqual(a, b);
        Assert.DoesNotContain("una-clave-larga", a);
        Assert.True(servicio.Verificar(a, "una-clave-larga"));
        Assert.False(servicio.Verificar(a, "otra-clave-larga"));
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
        var secreto = ApiSecretService.Rotar(usuario, Ahora);
        Assert.Equal(ApiSecretService.Hash(secreto), usuario.ApiSecretHash);
        Assert.NotEqual(secreto, ApiSecretService.Rotar(usuario, Ahora));
    }
}

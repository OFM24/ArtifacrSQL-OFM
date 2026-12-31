using Sso.Domain.Organizacion;
using static Sso.Domain.Tests.Catalogo;

namespace Sso.Domain.Tests;

public class OrganizacionTests
{
    private static readonly DateTime Ahora = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
    private readonly Empresa _grupo = new(TipoEmpresa, "Grupo Norte");
    private readonly Empresa _sur;
    private readonly Empresa _logistica;
    private readonly Empresa _este;

    public OrganizacionTests()
    {
        _sur = new(TipoEmpresa, "Filial Sur", matriz: _grupo);
        _logistica = new(TipoEmpresa, "Sur Logística", matriz: _sur);
        _este = new(TipoEmpresa, "Filial Este", matriz: _grupo);
    }

    [Fact]
    public void Una_empresa_puede_tener_hijas_a_cualquier_nivel_pero_sin_ciclos()
    {
        var ultima = _logistica;
        for (var i = 0; i < 50; i++)
            ultima = new Empresa(TipoEmpresa, $"Nivel {i}", matriz: ultima);
        Assert.True(ultima.Objeto.EstaEn(_grupo.ObjetoGuid));
        Assert.False(ultima.Objeto.EstaEn(_este.ObjetoGuid));

        Assert.Throws<DominioException>(() => _grupo.CambiarMatriz(ultima));
        Assert.Throws<DominioException>(() => _sur.CambiarMatriz(_sur));
        _sur.CambiarMatriz(_este);
        Assert.True(ultima.Objeto.EstaEn(_este.ObjetoGuid)); // Se mueve con toda su rama.
        _sur.CambiarMatriz(null);
        Assert.False(ultima.Objeto.EstaEn(_grupo.ObjetoGuid));
    }

    [Fact]
    public void Cada_tipo_solo_cuelga_de_los_permitidos()
    {
        var ventas = new Objeto(TipoUnidad, "Ventas", _sur.Objeto);
        var ana = NuevoUsuario("ana", en: ventas);
        Assert.Equal(_sur.ObjetoGuid, ana.Objeto.EmpresaMasCercana!.Guid);
        Assert.Throws<DominioException>(() => new Objeto(TipoUnidad, "Suelta"));
        Assert.Throws<DominioException>(() => new Objeto(TipoRecurso, "Pantalla", ana.Objeto));
        Assert.Throws<DominioException>(() => _este.Objeto.MoverA(ventas));
        Assert.Equal(_grupo.ObjetoGuid, _este.Objeto.PadreGuid); // Un intento fallido no cambia nada.
    }

    [Fact]
    public void Deshabilitar_una_empresa_afecta_a_toda_su_rama_y_a_nadie_mas()
    {
        var (dentro, fuera) = (NuevoUsuario("dentro", en: _logistica.Objeto), NuevoUsuario("fuera", en: _este.Objeto));
        foreach (var u in new[] { dentro, fuera })
            u.Verificar();
        _sur.Objeto.Deshabilitar();
        Assert.Equal((ResultadoAcceso.ObjetoDeshabilitado, false), (dentro.ComprobarAcceso(DateTime.UtcNow), dentro.PuedeUsarTokens));
        Assert.Equal((ResultadoAcceso.Permitido, true), (fuera.ComprobarAcceso(DateTime.UtcNow), fuera.PuedeUsarTokens));
        Assert.True(dentro.Objeto.Enabled);
        _sur.Objeto.Habilitar();
        Assert.True(dentro.PuedeUsarTokens);
    }

    [Fact]
    public void Sin_los_ascendientes_cargados_falla_en_vez_de_dar_por_activa_la_rama()
    {
        var usuario = NuevoUsuario("ana", en: _sur.Objeto);
        usuario.Objeto.Con(nameof(Objeto.Padre), null);
        Assert.Throws<InvalidOperationException>(() => usuario.Objeto.EstaActivo);
    }

    [Theory]
    [InlineData(" b-12.345 678 ", "B12345678")]
    [InlineData("ab", null)]
    [InlineData("ñ1234567", null)]
    [InlineData("123456789012345678901", null)]
    public void El_identificador_fiscal_se_normaliza(string texto, string? esperado)
    {
        if (esperado is null)
            Assert.Throws<DominioException>(() => IdentificadorFiscal.Crear(texto));
        else
            Assert.Equal(esperado, IdentificadorFiscal.Crear(texto).Valor);
    }

    private static Autoridad De(Usuario usuario, params Acceso[] accesos) => new(usuario, accesos, Ahora);

    [Fact]
    public void Administra_quien_tiene_permisos_por_su_rol_o_por_un_acceso_vigente()
    {
        var ana = NuevoUsuario("ana", RolUsuario, _logistica.Objeto);
        Acceso Acceso(DateTime desde, DateTime? hasta) => new(ana.Guid, _sur.Objeto, RolAdminEmpresa, desde, hasta);
        Assert.False(De(ana).Administra);
        Assert.True(De(ana, Acceso(Ahora, null)).Administra);
        Assert.False(De(ana, Acceso(Ahora.AddDays(-2), Ahora)).Administra);
        Assert.True(De(NuevoUsuario("root", RolAdmin)).Administra);
        Assert.True(De(NuevoUsuario("jefe", RolAdminEmpresa)).Administra); // Aún sin empresa.
    }

    [Fact]
    public void El_rol_vale_en_la_empresa_del_usuario_y_su_rama_salvo_que_sea_global()
    {
        var jefe = De(NuevoUsuario("jefe", RolAdminEmpresa, _sur.Objeto));
        Assert.True(jefe.Puede(Permiso.GestionarEmpresas, _sur.Objeto));
        Assert.True(jefe.Puede(Permiso.GestionarEmpresas, _logistica.Objeto));
        Assert.False(jefe.Puede(Permiso.GestionarEmpresas, _este.Objeto));
        Assert.False(jefe.Puede(Permiso.GestionarEmpresas, _grupo.Objeto));
        Assert.False(jefe.Puede(Permiso.GestionarEmpresas, null));
        Assert.False(jefe.Tiene(Permiso.GestionarAplicaciones));
        Assert.Equal([_sur.ObjetoGuid], jefe.Ramas(Permiso.VerUsuarios)!);

        var admin = De(NuevoUsuario("admin", RolAdmin));
        Assert.True(admin.Puede(Permiso.GestionarEmpresas, null));
        Assert.Null(admin.Ramas(Permiso.VerUsuarios));
        Assert.Empty(De(NuevoUsuario("ana", en: _sur.Objeto)).Ramas(Permiso.VerUsuarios)!);
        Assert.False(De(NuevoUsuario("suelto", RolAdminEmpresa)).Tiene(Permiso.VerUsuarios)); // Sin empresa no administra nada.
    }

    [Fact]
    public void Un_permiso_para_todas_las_empresas_no_cuenta_en_un_rol_de_empresa_aunque_la_tabla_se_lo_de()
    {
        var rol = new Rol(Guid.NewGuid(), CodigoRol.AdminEmpresa, false, Permisos);
        Assert.True(rol.Concede(Permiso.VerUsuarios));
        Assert.False(rol.Concede(Permiso.GestionarAplicaciones));
    }

    [Fact]
    public void Un_acceso_da_un_rol_en_otra_rama_mientras_esta_vigente()
    {
        var ana = NuevoUsuario("ana", en: _este.Objeto);
        Acceso Conceder(int desde, int? hasta) =>
            new(ana.Guid, _sur.Objeto, RolAdminEmpresa, Ahora.AddDays(desde), hasta is { } h ? Ahora.AddDays(h) : null);
        Assert.True(De(ana, Conceder(0, null)).Puede(Permiso.VerUsuarios, _logistica.Objeto));
        Assert.False(De(ana, Conceder(0, null)).Puede(Permiso.VerUsuarios, _este.Objeto));
        Assert.False(De(ana, Conceder(1, null)).Puede(Permiso.VerUsuarios, _sur.Objeto));
        Assert.False(De(ana, Conceder(-2, 0)).Puede(Permiso.VerUsuarios, _sur.Objeto));
        Assert.Throws<DominioException>(() => Conceder(0, 0));
        Assert.Throws<DominioException>(() => new Acceso(ana.Guid, _sur.Objeto, RolAdmin, Ahora));
    }

    [Fact]
    public void Nadie_asigna_ni_administra_mas_permisos_de_los_que_tiene()
    {
        var jefe = De(NuevoUsuario("jefe", RolAdminEmpresa, _sur.Objeto));
        Assert.True(jefe.PuedeAsignar(RolAdminEmpresa, _logistica.Objeto));
        Assert.False(jefe.PuedeAsignar(RolAdminEmpresa, _este.Objeto));
        Assert.False(jefe.PuedeAsignar(RolAdmin, _sur.Objeto));
        Assert.True(jefe.PuedeGestionar(NuevoUsuario("ana", en: _logistica.Objeto)));
        Assert.False(jefe.PuedeGestionar(NuevoUsuario("ana", RolAdmin, _logistica.Objeto))); // Aunque esté en su empresa.
        Assert.False(jefe.PuedeGestionar(NuevoUsuario("ana"))); // Sin empresa: solo un rol global.
    }

    [Fact]
    public void Un_SSO_solo_vale_para_la_rama_de_su_empresa()
    {
        var (general, delSur) = (
            new ProveedorSso(TipoProveedor, "Grupo", "https://sso.example.com/", "core"),
            new ProveedorSso(TipoProveedor, "Sur", "https://sur.example.com", "core", _sur.Objeto)
        );
        var (ana, luis) = (NuevoUsuario("ana", en: _logistica.Objeto), NuevoUsuario("luis", en: _este.Objeto));
        Assert.True(new IdentidadSso(luis.Objeto, general, "1", Ahora).EsValida);
        Assert.Throws<DominioException>(() => new IdentidadSso(luis.Objeto, delSur, "1", Ahora));

        var identidad = new IdentidadSso(ana.Objeto, delSur, "1", Ahora);
        var token = new TokenSso(identidad, TipoTokenSso.Acceso, "valor-secreto", Ahora, Ahora.AddHours(1));
        Assert.Equal((Secretos.Hash("valor-secreto"), true, false), (token.Hash, token.EsValido(Ahora), token.EsValido(Ahora.AddHours(1))));
        ana.AsignarA(_este.Objeto);
        Assert.False(token.EsValido(Ahora)); // Ya no está en la empresa de ese SSO.
        ana.AsignarA(_sur.Objeto);
        delSur.Objeto.Deshabilitar();
        Assert.False(token.EsValido(Ahora));
        delSur.Objeto.Habilitar();
        Assert.True(token.EsValido(Ahora));
        token.Revocar(Ahora);
        Assert.False(token.EsValido(Ahora));
    }

    [Theory]
    [InlineData("http://sso.example.com")]
    [InlineData("sso.example.com")]
    [InlineData("https://sso.example.com/?x=1")]
    public void El_issuer_debe_ser_una_URL_https(string issuer) =>
        Assert.Throws<DominioException>(() => new ProveedorSso(TipoProveedor, "X", issuer, null));
}

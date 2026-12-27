namespace Sso.Domain;

public class AuditoriaLogin
{
    private AuditoriaLogin() { }

    public AuditoriaLogin(Guid? usuarioGuid, ResultadoAcceso resultado, string? ip, DateTime fechaUtc) =>
        (UsuarioGuid, Resultado, Ip, Fecha) = (usuarioGuid, resultado, ip, fechaUtc);

    public long Id { get; private set; }

    /// <summary>Nulo si el identificador no corresponde a ningún usuario.</summary>
    public Guid? UsuarioGuid { get; private set; }
    public ResultadoAcceso Resultado { get; private set; }
    public string? Ip { get; private set; }
    public DateTime Fecha { get; private set; }
}

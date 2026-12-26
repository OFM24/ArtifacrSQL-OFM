namespace Artifact.Sso.MySql.Entities;

public class AuditoriaLogin
{
    public long Id { get; set; }

    /// <summary>Nulo si el identificador no corresponde a ningún usuario.</summary>
    public Guid? UsuarioGuid { get; set; }
    public ResultadoAcceso Resultado { get; set; }
    public string? Ip { get; set; }
    public DateTime Fecha { get; set; }
}

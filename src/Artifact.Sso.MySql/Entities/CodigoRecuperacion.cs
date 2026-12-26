namespace Artifact.Sso.MySql.Entities;

/// <summary>Código de un solo uso para entrar sin la aplicación de autenticación.</summary>
public class CodigoRecuperacion
{
    public long Id { get; set; }
    public Guid UsuarioGuid { get; set; }
    public required string CodigoHash { get; set; }
    public DateTime? UsadoEn { get; set; }
}

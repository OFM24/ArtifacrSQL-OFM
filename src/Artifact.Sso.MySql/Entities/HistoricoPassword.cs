namespace Artifact.Sso.MySql.Entities;

/// <summary>Hash de una contraseña anterior, para impedir su reutilización.</summary>
public class HistoricoPassword
{
    public long Id { get; set; }
    public Guid UsuarioGuid { get; set; }
    public required string PasswordHash { get; set; }
    public DateTime FechaCreado { get; set; }
}

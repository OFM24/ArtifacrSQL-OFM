namespace Artifact.Sso.MySql.Entities;

public class Rol
{
    /// <summary>Identificadores sembrados por 003_roles.sql.</summary>
    public const int AdminId = 1;
    public const int UsuarioId = 2;

    public const string Admin = "Admin";
    public const string Usuario = "Usuario";

    public int Id { get; set; }
    public required string Nombre { get; set; }
    public string? Descripcion { get; set; }
}

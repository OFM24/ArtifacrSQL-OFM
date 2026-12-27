namespace Sso.Domain;

/// <summary>Los roles los crean los scripts SQL; la aplicación solo los lee.</summary>
public class Rol
{
    /// <summary>Identificadores sembrados por 003_roles.sql.</summary>
    public const int AdminId = 1;
    public const int UsuarioId = 2;

    public const string Admin = "Admin";
    public const string Usuario = "Usuario";

    private Rol() { }

    public int Id { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string? Descripcion { get; private set; }
}

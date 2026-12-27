namespace Sso.Domain;

/// <summary>Código de un solo uso para entrar sin la aplicación de autenticación.</summary>
public class CodigoRecuperacion
{
    private CodigoRecuperacion() { }

    public CodigoRecuperacion(Guid usuarioGuid, string codigoHash) => (UsuarioGuid, CodigoHash) = (usuarioGuid, codigoHash);

    public long Id { get; private set; }
    public Guid UsuarioGuid { get; private set; }
    public string CodigoHash { get; private set; } = null!;
    public DateTime? UsadoEn { get; private set; }
}

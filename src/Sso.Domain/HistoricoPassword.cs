namespace Sso.Domain;

/// <summary>Hash de una contraseña anterior, para impedir su reutilización.</summary>
public class HistoricoPassword
{
    private HistoricoPassword() { }

    public HistoricoPassword(Guid usuarioGuid, string passwordHash, DateTime fechaUtc) =>
        (UsuarioGuid, PasswordHash, FechaCreado) = (usuarioGuid, passwordHash, fechaUtc);

    public long Id { get; private set; }
    public Guid UsuarioGuid { get; private set; }
    public string PasswordHash { get; private set; } = null!;
    public DateTime FechaCreado { get; private set; }
}

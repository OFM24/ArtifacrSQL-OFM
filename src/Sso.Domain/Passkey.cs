namespace Sso.Domain;

/// <summary>Credencial WebAuthn de un usuario. Solo se conoce su clave pública.</summary>
public class Passkey
{
    public const int NombreMaximo = 100;
    public const int MaximoPorUsuario = 10;

    private Passkey() { }

    public Passkey(Guid usuarioGuid, string nombre, byte[] credencialId, byte[] clavePublica, long contador, DateTime ahoraUtc)
    {
        nombre = nombre.Trim();
        if (nombre.Length is 0 or > NombreMaximo)
            throw new DominioException($"El nombre de la passkey es obligatorio (máximo {NombreMaximo} caracteres).");
        (UsuarioGuid, Nombre, CredencialId, ClavePublica, Contador, FechaCreado) = (
            usuarioGuid,
            nombre,
            credencialId,
            clavePublica,
            contador,
            ahoraUtc
        );
    }

    public Guid Guid { get; private set; } = Guid.NewGuid();
    public Guid UsuarioGuid { get; private set; }
    public string Nombre { get; private set; } = null!;
    public byte[] CredencialId { get; private set; } = null!;
    public byte[] ClavePublica { get; private set; } = null!;

    /// <summary>Usos según el dispositivo. Si retrocede, la credencial se ha clonado. Muchos dispositivos envían siempre 0.</summary>
    public long Contador { get; private set; }
    public DateTime FechaCreado { get; private set; }
    public DateTime? UltimoUso { get; private set; }
}

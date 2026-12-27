using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Sso.Domain;

/// <summary>Secretos aleatorios de alta entropía. Con ella basta SHA-256 y se pueden buscar por hash; no sirve para contraseñas.</summary>
public static class Secretos
{
    public static string NuevoApiSecret() => "sso_" + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string secreto) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secreto)));
}

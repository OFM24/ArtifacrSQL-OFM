using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Artifact.Sso.MySql.Entities;

namespace Artifact.Sso.MySql.Security;

/// <summary>Genera API secrets de 256 bits. Con esa entropía basta SHA-256 y se puede buscar por hash.</summary>
public static class ApiSecretService
{
    /// <summary>Asigna un secreto nuevo al usuario y devuelve su valor, que no se podrá recuperar después.</summary>
    public static string Rotar(Usuario usuario, DateTime expiraUtc)
    {
        var secreto = "sso_" + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        usuario.ApiSecretHash = Hash(secreto);
        usuario.ApiSecretExpira = expiraUtc;
        return secreto;
    }

    public static string Hash(string secreto) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secreto)));
}

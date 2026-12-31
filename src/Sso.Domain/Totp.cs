using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Sso.Domain;

/// <summary>Códigos TOTP (RFC 6238) de 6 dígitos cada 30 segundos con HMAC-SHA1, lo que admiten todas las aplicaciones.</summary>
public static class Totp
{
    private const int SegundosPorPaso = 30;
    private const string Alfabeto = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static byte[] NuevoSecreto() => RandomNumberGenerator.GetBytes(20);

    public static long Paso(DateTimeOffset momento) => momento.ToUnixTimeSeconds() / SegundosPorPaso;

    public static string Codigo(byte[] secreto, long paso)
    {
        Span<byte> contador = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(contador, paso);
        Span<byte> hash = stackalloc byte[20];
        HMACSHA1.HashData(secreto, contador, hash);
        var valor = BinaryPrimitives.ReadInt32BigEndian(hash[(hash[19] & 0xf)..]) & 0x7fffffff;
        return (valor % 1_000_000).ToString("D6");
    }

    /// <summary>Paso al que corresponde el código, con un margen de ±1, o null si no es válido.</summary>
    /// <remarks>Quien llama debe impedir que se reutilice un paso ya consumido.</remarks>
    public static long? Validar(byte[] secreto, string codigo, DateTimeOffset ahora)
    {
        var recibido = Encoding.UTF8.GetBytes(codigo);
        long? valido = null;
        for (var paso = Paso(ahora) - 1; paso <= Paso(ahora) + 1; paso++)
            if (CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Codigo(secreto, paso)), recibido))
                valido = paso;
        return valido;
    }

    public static string Base32(byte[] datos)
    {
        var texto = new StringBuilder();
        var acumulado = 0;
        var bits = 0;
        foreach (var b in datos)
        {
            acumulado = (acumulado << 8 | b) & 0xffff;
            for (bits += 8; bits >= 5; bits -= 5)
                texto.Append(Alfabeto[acumulado >> (bits - 5) & 31]);
        }
        if (bits > 0)
            texto.Append(Alfabeto[acumulado << (5 - bits) & 31]);
        return texto.ToString();
    }
}

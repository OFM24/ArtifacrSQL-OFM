using System.Buffers.Text;
using System.Security.Cryptography;

namespace Sso.Domain;

/// <summary>
/// Credencial opaca para que un script o una integración llame a una API en nombre del usuario. No es un JWT a propósito:
/// solo la puede validar el SSO, así que revocarla surte efecto al momento.
/// </summary>
/// <remarks>El uso y la revocación se registran en el repositorio con operaciones atómicas.</remarks>
public class TokenLargaDuracion
{
    /// <summary>Permite reconocerlo y que los escáneres de secretos lo detecten si alguien lo publica.</summary>
    public const string Prefijo = "ssolt_";
    public const int MesesMaximo = 24;
    public const int MaximoPorUsuario = 10;
    public const int NombreMaximo = 100;
    private const int BytesAleatorios = 48; // 384 bits.
    private static readonly int Longitud = Prefijo.Length + Base64Url.GetEncodedLength(BytesAleatorios);

    private TokenLargaDuracion() { }

    /// <summary>Crea el token y devuelve su valor, que no se podrá recuperar después.</summary>
    public static (TokenLargaDuracion Token, string Valor) Emitir(Guid usuarioGuid, string nombre, string api, int meses, DateTime ahoraUtc)
    {
        nombre = nombre.Trim();
        if (nombre.Length is 0 or > NombreMaximo)
            throw new DominioException($"El nombre del token es obligatorio (máximo {NombreMaximo} caracteres).");
        if (meses is < 1 or > MesesMaximo)
            throw new DominioException($"La duración debe estar entre 1 y {MesesMaximo} meses.");
        var valor = Prefijo + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(BytesAleatorios));
        return (
            new TokenLargaDuracion
            {
                UsuarioGuid = usuarioGuid,
                Nombre = nombre,
                Api = api,
                Hash = Secretos.Hash(valor),
                FechaCreado = ahoraUtc,
                Expira = ahoraUtc.AddMonths(meses),
            },
            valor
        );
    }

    /// <summary>Descarta lo que no puede ser un token de este tipo sin consultar nada.</summary>
    public static bool TieneFormato(string? valor) => valor?.Length == Longitud && valor.StartsWith(Prefijo, StringComparison.Ordinal);

    public Guid Guid { get; private set; } = Guid.NewGuid();
    public Guid UsuarioGuid { get; private set; }
    public string Nombre { get; private set; } = null!;

    /// <summary>ClientId de la única API que puede aceptarlo.</summary>
    public string Api { get; private set; } = null!;
    public string Hash { get; private set; } = null!;
    public DateTime FechaCreado { get; private set; }
    public DateTime Expira { get; private set; }
    public DateTime? UltimoUso { get; private set; }
    public DateTime? RevocadoEn { get; private set; }

    public bool EstaVigente(DateTime ahoraUtc) => RevocadoEn is null && ahoraUtc < Expira;
}

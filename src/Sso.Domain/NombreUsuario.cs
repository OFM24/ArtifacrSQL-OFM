using System.Text.RegularExpressions;

namespace Sso.Domain;

/// <summary>Nombre con el que se inicia sesión. No admite '@', para distinguirlo de un email.</summary>
public sealed partial record NombreUsuario
{
    public const int LongitudMaxima = 64;
    public string Valor { get; }

    private NombreUsuario(string valor) => Valor = valor;

    public static NombreUsuario Crear(string texto)
    {
        var valor = texto.Trim();
        return Formato().IsMatch(valor)
            ? new(valor)
            : throw new DominioException(
                "El nombre de usuario debe tener entre 3 y 64 caracteres: letras sin acento, números, punto, guion o guion bajo."
            );
    }

    /// <inheritdoc cref="Email.Restaurar"/>
    public static NombreUsuario Restaurar(string valor) => new(valor);

    public override string ToString() => Valor;

    [GeneratedRegex(@"\A[A-Za-z0-9._-]{3,64}\z")]
    private static partial Regex Formato();
}

using System.Text.RegularExpressions;

namespace Sso.Domain;

/// <summary>Dirección de correo en minúsculas.</summary>
public sealed partial record Email
{
    public const int LongitudMaxima = 254;
    public string Valor { get; }

    private Email(string valor) => Valor = valor;

    public static Email Crear(string texto)
    {
        var valor = texto.Trim().ToLowerInvariant();
        return valor.Length <= LongitudMaxima && Formato().IsMatch(valor)
            ? new(valor)
            : throw new DominioException("El email no es válido.");
    }

    /// <summary>Recupera un valor guardado, o lo prepara para buscarlo, sin validarlo: endurecer la regla no debe impedir leer cuentas antiguas.</summary>
    public static Email Restaurar(string valor) => new(valor);

    public override string ToString() => Valor;

    [GeneratedRegex(@"\A[^@\s]+@[^@\s]+\.[^@\s]+\z")]
    private static partial Regex Formato();
}

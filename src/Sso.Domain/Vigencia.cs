namespace Sso.Domain;

/// <summary>Periodo que incluye su inicio y excluye su final. Sin final, no caduca.</summary>
internal static class Vigencia
{
    public static void Comprobar(DateTime desde, DateTime? hasta)
    {
        if (hasta <= desde)
            throw new DominioException("La fecha de fin debe ser posterior a la de inicio.");
    }

    public static bool Incluye(DateTime desde, DateTime? hasta, DateTime momento) => momento >= desde && !(momento >= hasta);
}

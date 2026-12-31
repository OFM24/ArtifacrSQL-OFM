namespace Sso.Domain;

internal static class Texto
{
    /// <param name="campo">Con su artículo, para el mensaje: "El nombre".</param>
    public static string Obligatorio(string texto, int maximo, string campo)
    {
        var valor = texto.Trim();
        return valor.Length > 0 && valor.Length <= maximo
            ? valor
            : throw new DominioException($"{campo} es un dato obligatorio (máximo {maximo} caracteres).");
    }
}

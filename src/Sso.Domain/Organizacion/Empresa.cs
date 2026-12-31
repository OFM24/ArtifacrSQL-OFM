using System.Text.RegularExpressions;

namespace Sso.Domain.Organizacion;

/// <summary>Empresa matriz o filial. Puede tener cualquier número de hijas, y estas las suyas.</summary>
public class Empresa
{
    public const int RazonSocialMaximo = Objeto.NombreMaximo;

    private Empresa() { }

    /// <param name="tipo">El tipo <see cref="TiposObjeto.Empresa"/>.</param>
    /// <param name="matriz">Nulo si no depende de otra.</param>
    public Empresa(TipoObjeto tipo, string razonSocial, IdentificadorFiscal? identificador = null, Empresa? matriz = null)
    {
        Objeto = new Objeto(tipo, razonSocial, matriz?.Objeto);
        (ObjetoGuid, RazonSocial, IdentificadorFiscal) = (Objeto.Guid, Objeto.Nombre, identificador);
        Objeto.Validar();
    }

    public Guid Guid { get; private set; } = Guid.CreateVersion7();
    public Guid ObjetoGuid { get; private set; }
    public Objeto Objeto { get; private set; } = null!;
    public string RazonSocial { get; private set; } = null!;

    /// <summary>Cada filial tiene el suyo. Es opcional, pero no se repite.</summary>
    public IdentificadorFiscal? IdentificadorFiscal { get; private set; }

    public void Cambiar(string razonSocial, IdentificadorFiscal? identificador)
    {
        Objeto.Renombrar(razonSocial);
        (RazonSocial, IdentificadorFiscal) = (Objeto.Nombre, identificador);
    }

    public void CambiarMatriz(Empresa? matriz) => Objeto.MoverA(matriz?.Objeto);
}

/// <summary>NIF, VAT o equivalente, en mayúsculas y sin separadores. No comprueba las reglas de cada país.</summary>
public sealed partial record IdentificadorFiscal
{
    public const int LongitudMaxima = 20;
    public string Valor { get; }

    private IdentificadorFiscal(string valor) => Valor = valor;

    public static IdentificadorFiscal Crear(string texto)
    {
        var valor = Separadores().Replace(texto, "").ToUpperInvariant();
        return Formato().IsMatch(valor)
            ? new(valor)
            : throw new DominioException($"El identificador fiscal debe tener entre 4 y {LongitudMaxima} letras sin acento o números.");
    }

    /// <inheritdoc cref="Email.Restaurar"/>
    public static IdentificadorFiscal Restaurar(string valor) => new(valor);

    public override string ToString() => Valor;

    [GeneratedRegex(@"[\s./-]")]
    private static partial Regex Separadores();

    [GeneratedRegex(@"\A[A-Z0-9]{4,20}\z")]
    private static partial Regex Formato();
}

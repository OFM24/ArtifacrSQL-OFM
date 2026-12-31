using System.Reflection;

namespace Sso.Domain.Tests;

/// <summary>Coloca una entidad en un estado concreto, incluso uno que sus métodos no permiten, solo para preparar tests.</summary>
public static class Estado
{
    public static T Con<T>(this T entidad, string propiedad, object? valor)
        where T : class
    {
        typeof(T).GetProperty(propiedad, BindingFlags.Public | BindingFlags.Instance)!.SetValue(entidad, valor);
        return entidad;
    }
}

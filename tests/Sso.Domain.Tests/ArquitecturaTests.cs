using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace Sso.Domain.Tests;

public class ArquitecturaTests
{
    [Fact]
    public void El_dominio_no_depende_de_nada()
    {
        Assert.All(typeof(Usuario).Assembly.GetReferencedAssemblies(), a => Assert.StartsWith("System.", a.Name));
        // Una referencia sin usar no aparece en el ensamblado: se mira también el proyecto.
        var proyecto = XDocument.Load(Path.Combine(Path.GetDirectoryName(Ruta())!, "..", "..", "src", "Sso.Domain", "Sso.Domain.csproj"));
        Assert.DoesNotContain(proyecto.Descendants(), e =>
            e.Name.LocalName is "PackageReference" or "ProjectReference" or "FrameworkReference"
        );
    }

    [Fact]
    public void El_estado_de_las_entidades_no_se_puede_cambiar_desde_fuera()
    {
        var abiertas = typeof(Usuario)
            .Assembly.GetExportedTypes()
            .SelectMany(t => t.GetProperties())
            .Where(p => p.SetMethod?.IsPublic == true && !SoloAlCrear(p) && p.DeclaringType!.Assembly == typeof(Usuario).Assembly)
            .Select(p => $"{p.DeclaringType!.Name}.{p.Name}");
        Assert.Empty(abiertas);
    }

    /// <summary>Las propiedades "init" de los records son inmutables.</summary>
    private static bool SoloAlCrear(System.Reflection.PropertyInfo p) =>
        p.SetMethod!.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));

    private static string Ruta([CallerFilePath] string ruta = "") => ruta;
}

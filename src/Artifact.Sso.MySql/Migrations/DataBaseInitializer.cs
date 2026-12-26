using DbUp;

namespace Artifact.Sso.MySql.Migrations;

/// <summary>Crea la base de datos si falta y aplica, en orden, los scripts embebidos pendientes.</summary>
public class DataBaseInitializer(string connectionString)
{
    public IReadOnlyList<string> Aplicar()
    {
        EnsureDatabase.For.MySqlDatabase(connectionString);
        var resultado = DeployChanges.To
            .MySqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(DataBaseInitializer).Assembly, n => n.EndsWith(".sql", StringComparison.Ordinal))
            .LogToConsole()
            .Build()
            .PerformUpgrade();

        if (!resultado.Successful)
            throw new InvalidOperationException($"Falló el script '{resultado.ErrorScript?.Name}'.", resultado.Error);
        return resultado.Scripts.Select(s => s.Name).ToList();
    }
}

namespace Sso.Domain;

/// <summary>Desde dónde se accede.</summary>
/// <param name="Cliente">ClientId de la aplicación que hizo el login, si no fue la web del SSO.</param>
/// <param name="Red">Red de la IP (/24 en IPv4, /48 en IPv6), para reconocer accesos desde un sitio habitual.</param>
/// <param name="DispositivoId">Identificador aleatorio guardado en una cookie del navegador.</param>
public record ContextoAcceso(TipoSesion Tipo, string? Cliente, string? Ip, string? Red, string? UserAgent, Guid? DispositivoId)
{
    public static string DescribirDispositivo(string? agente)
    {
        if (string.IsNullOrEmpty(agente))
            return "Dispositivo desconocido";
        string? Primero(params (string Marca, string Nombre)[] opciones) =>
            opciones.FirstOrDefault(o => agente.Contains(o.Marca, StringComparison.OrdinalIgnoreCase)).Nombre;
        var navegador = Primero(("Edg", "Edge"), ("OPR", "Opera"), ("Firefox", "Firefox"), ("Chrome", "Chrome"), ("Safari", "Safari"))
            ?? "Aplicación";
        var sistema = Primero(
            ("Android", "Android"),
            ("iPhone", "iPhone"),
            ("iPad", "iPad"),
            ("Windows", "Windows"),
            ("Mac OS", "macOS"),
            ("Linux", "Linux")
        );
        return sistema is null ? navegador : $"{navegador} en {sistema}";
    }
}

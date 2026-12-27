namespace Artifact.Sso.MySql.Context;

/// <summary>Último eslabón de la auditoría.</summary>
internal class CadenaAuditoria
{
    public int Id { get; private set; }
    public long Ultimo { get; private set; }
    public string Sello { get; private set; } = null!;
    public string? Clave { get; private set; }
}

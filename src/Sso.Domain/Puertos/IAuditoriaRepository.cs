namespace Sso.Domain.Puertos;

public interface IAuditoriaRepository
{
    /// <summary>Añade el evento al final de la cadena y, en la misma transacción, guarda los cambios pendientes.</summary>
    Task RegistrarAsync(EventoAuditoria evento, CancellationToken ct = default);

    /// <param name="usuario">Nulo para ver los de todos.</param>
    /// <param name="antesDe">Solo los anteriores a este Id, para paginar.</param>
    Task<IReadOnlyList<EventoAuditoria>> UltimosAsync(Guid? usuario, int cantidad, long? antesDe = null, CancellationToken ct = default);

    /// <summary>Recorre la cadena. Devuelve el Id del primer evento alterado o que falta, o null si está intacta.</summary>
    Task<long?> BuscarAlteracionAsync(CancellationToken ct = default);
}

/// <summary>Calcula el sello con una clave que no está al alcance de quien solo accede a la base de datos.</summary>
public interface ISelloAuditoria
{
    string Sellar(string contenido);
}

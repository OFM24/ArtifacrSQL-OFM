namespace Sso.Domain.Puertos;

public interface IUnidadDeTrabajo
{
    /// <summary>
    /// Todo lo que haga el trabajo a través de los repositorios se guarda junto, o no se guarda nada. Si la conexión falla puede repetirse desde el
    /// principio: debe leer dentro lo que vaya a cambiar y dejar para después lo que no se pueda deshacer, como enviar un correo.
    /// </summary>
    Task<T> EnTransaccionAsync<T>(Func<Task<T>> trabajo, CancellationToken ct = default);
}

namespace Sso.Domain;

/// <summary>Un dato incumple una regla del dominio. El mensaje se puede mostrar al usuario.</summary>
public class DominioException(string mensaje, Exception? causa = null) : Exception(mensaje, causa);

/// <summary>El nombre de usuario o el email ya existen. No dice cuál, para no revelar cuentas.</summary>
public sealed class UsuarioDuplicadoException(Exception? causa = null)
    : DominioException("El nombre de usuario o el email no están disponibles.", causa);

public sealed class IdentificadorFiscalDuplicadoException(Exception? causa = null)
    : DominioException("Ya hay otra empresa con ese identificador fiscal.", causa);

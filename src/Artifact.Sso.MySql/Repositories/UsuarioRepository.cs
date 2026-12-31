using System.Linq.Expressions;
using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Sso.Domain;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class UsuarioRepository(SsoDbContext db) : IUsuarioRepository
{
    // En una sola consulta, que se hace en cada petición: ni los permisos de un rol ni los padres de un tipo llegan a la decena.
    private IQueryable<Usuario> Completos => db.Usuarios.Include(u => u.Objeto.Tipo.Padres).Include(u => u.Rol.Permisos).AsSingleQuery();

    public Task<Usuario?> ObtenerAsync(Guid guid, CancellationToken ct = default) => BuscarAsync(u => u.Guid == guid, ct);

    public Task<Usuario?> BuscarPorLoginAsync(string identificador, CancellationToken ct = default)
    {
        var valor = identificador.Trim();
        // El nombre de usuario no admite '@', así que ambos espacios de nombres no se solapan.
        if (valor.Contains('@'))
        {
            var email = Email.Restaurar(valor);
            return BuscarAsync(u => u.Email == email, ct);
        }
        var nombre = NombreUsuario.Restaurar(valor);
        return BuscarAsync(u => u.NombreUsuario == nombre, ct);
    }

    public Task<Usuario?> BuscarPorApiSecretAsync(string apiSecret, DateTime ahoraUtc, CancellationToken ct = default)
    {
        var hash = Secretos.Hash(apiSecret);
        return BuscarAsync(u => u.ApiSecretHash == hash && u.ApiSecretExpira > ahoraUtc, ct);
    }

    public Task<bool> ExisteAsync(NombreUsuario nombreUsuario, Email email, CancellationToken ct = default) =>
        db.Usuarios.AnyAsync(u => u.NombreUsuario == nombreUsuario || u.Email == email, ct);

    public Task<bool> HayAdministradorAsync(CancellationToken ct = default) =>
        db.Usuarios.AnyAsync(u => u.Rol.Codigo == CodigoRol.Admin, ct);

    public async Task<IReadOnlyList<Usuario>> ListarAsync(
        string? texto,
        int cantidad,
        IReadOnlyCollection<Guid>? ramas = null,
        CancellationToken ct = default
    )
    {
        IQueryable<Usuario> usuarios = db.Usuarios;
        if (texto?.Trim() is { Length: > 0 } inicio)
        {
            var patron = inicio.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            usuarios = db.Usuarios.FromSql($"SELECT * FROM `usuarios` WHERE `NombreUsuario` LIKE {patron} OR `Email` LIKE {patron}");
        }
        if (ramas is not null)
        {
            var objetos = db.Ramas(ramas);
            usuarios = usuarios.Where(u => objetos.Any(o => o.Guid == u.ObjetoGuid));
        }
        return await usuarios
            .Include(u => u.Objeto)
            .Include(u => u.Rol)
            .AsNoTracking()
            .OrderBy(u => u.FechaCreado)
            .Take(cantidad)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Rol>> RolesAsync(CancellationToken ct = default) =>
        await db.Roles.Include(r => r.Permisos).OrderBy(r => r.Guid).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> UltimosPasswordHashAsync(Guid guid, int cantidad, CancellationToken ct = default) =>
        await db
            .HistoricoPasswords.Where(h => h.UsuarioGuid == guid)
            .OrderByDescending(h => h.Id)
            .Take(cantidad)
            .Select(h => h.PasswordHash)
            .ToListAsync(ct);

    public async Task<bool> RegistrarFalloAsync(Guid guid, int maximo, DateTime bloqueadoHastaUtc, CancellationToken ct = default)
    {
        // Dos sentencias a propósito: MySQL evalúa los SET de izquierda a derecha.
        await db
            .Usuarios.Where(u => u.Guid == guid)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IntentosFallidos, u => u.IntentosFallidos + 1), ct);
        return await db
                .Usuarios.Where(u => u.Guid == guid && u.IntentosFallidos >= maximo)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(u => u.BloqueadoHasta, bloqueadoHastaUtc).SetProperty(u => u.IntentosFallidos, 0),
                    ct
                ) == 1;
    }

    public void Agregar(Usuario usuario) => db.Usuarios.Add(usuario);

    public void AgregarHistorico(Usuario usuario, DateTime ahoraUtc) =>
        db.HistoricoPasswords.Add(new HistoricoPassword(usuario.Guid, usuario.PasswordHash, ahoraUtc));

    public async Task GuardarAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            throw new UsuarioDuplicadoException(ex);
        }
    }

    private async Task<Usuario?> BuscarAsync(Expression<Func<Usuario, bool>> condicion, CancellationToken ct)
    {
        var usuario = await Completos.SingleOrDefaultAsync(condicion, ct);
        await db.CargarLinajeAsync(usuario?.Objeto, ct);
        return usuario;
    }
}

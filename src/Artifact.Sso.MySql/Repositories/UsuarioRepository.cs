using Artifact.Sso.MySql.Context;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Sso.Domain;
using Sso.Domain.Puertos;

namespace Artifact.Sso.MySql.Repositories;

public class UsuarioRepository(SsoDbContext db) : IUsuarioRepository
{
    private IQueryable<Usuario> Completos => db.Usuarios.Include(u => u.Objeto).Include(u => u.Rol);

    public Task<Usuario?> ObtenerAsync(Guid guid, CancellationToken ct = default) =>
        Completos.SingleOrDefaultAsync(u => u.Guid == guid, ct);

    public Task<Usuario?> BuscarPorLoginAsync(string identificador, CancellationToken ct = default)
    {
        var valor = identificador.Trim();
        // El nombre de usuario no admite '@', así que ambos espacios de nombres no se solapan.
        if (valor.Contains('@'))
        {
            var email = Email.Restaurar(valor);
            return Completos.SingleOrDefaultAsync(u => u.Email == email, ct);
        }
        var nombre = NombreUsuario.Restaurar(valor);
        return Completos.SingleOrDefaultAsync(u => u.NombreUsuario == nombre, ct);
    }

    public Task<Usuario?> BuscarPorApiSecretAsync(string apiSecret, CancellationToken ct = default)
    {
        var hash = Secretos.Hash(apiSecret);
        var ahora = DateTime.UtcNow;
        return Completos.SingleOrDefaultAsync(u => u.ApiSecretHash == hash && u.ApiSecretExpira > ahora, ct);
    }

    public Task<bool> ExisteAsync(NombreUsuario nombreUsuario, Email email, CancellationToken ct = default) =>
        db.Usuarios.AnyAsync(u => u.NombreUsuario == nombreUsuario || u.Email == email, ct);

    public Task<bool> HayAdministradorAsync(CancellationToken ct = default) =>
        db.Usuarios.AnyAsync(u => u.RolId == Rol.AdminId, ct);

    public async Task<IReadOnlyList<Usuario>> ListarAsync(string? texto, int cantidad, CancellationToken ct = default)
    {
        var usuarios = db.Usuarios.FromSql($"SELECT * FROM `usuarios`");
        if (texto?.Trim() is { Length: > 0 } inicio)
        {
            var patron = inicio.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            usuarios = db.Usuarios.FromSql($"SELECT * FROM `usuarios` WHERE `NombreUsuario` LIKE {patron} OR `Email` LIKE {patron}");
        }
        return await usuarios.Include(u => u.Objeto).Include(u => u.Rol).AsNoTracking().OrderBy(u => u.FechaCreado).Take(cantidad).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Rol>> RolesAsync(CancellationToken ct = default) => await db.Roles.AsNoTracking().OrderBy(r => r.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> UltimosPasswordHashAsync(Guid guid, int cantidad, CancellationToken ct = default) =>
        await db.HistoricoPasswords.Where(h => h.UsuarioGuid == guid)
            .OrderByDescending(h => h.Id).Take(cantidad).Select(h => h.PasswordHash).ToListAsync(ct);

    public async Task<bool> RegistrarFalloAsync(Guid guid, int maximo, DateTime bloqueadoHastaUtc, CancellationToken ct = default)
    {
        // Dos sentencias a propósito: MySQL evalúa los SET de izquierda a derecha.
        await db.Usuarios.Where(u => u.Guid == guid)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IntentosFallidos, u => u.IntentosFallidos + 1), ct);
        return await db.Usuarios.Where(u => u.Guid == guid && u.IntentosFallidos >= maximo)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.BloqueadoHasta, bloqueadoHastaUtc)
                .SetProperty(u => u.IntentosFallidos, 0), ct) == 1;
    }

    public void Agregar(Usuario usuario) => db.Usuarios.Add(usuario);

    public void AgregarHistorico(Usuario usuario) => db.HistoricoPasswords.Add(new HistoricoPassword(usuario.Guid, usuario.PasswordHash, DateTime.UtcNow));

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
}

using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Sso.Domain;

namespace Artifact.Sso.MySql.Context;

/// <summary>El esquema lo crean los scripts de Migrations/Scripts, no las migraciones de EF.</summary>
public class SsoDbContext(DbContextOptions<SsoDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<Objeto> Objetos => Set<Objeto>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<HistoricoPassword> HistoricoPasswords => Set<HistoricoPassword>();
    public DbSet<EventoAuditoria> Auditoria => Set<EventoAuditoria>();
    internal DbSet<CadenaAuditoria> CadenaAuditoria => Set<CadenaAuditoria>();
    public DbSet<RolAplicacion> RolesAplicacion => Set<RolAplicacion>();
    public DbSet<AsignacionRol> AsignacionesRol => Set<AsignacionRol>();
    public DbSet<Passkey> Passkeys => Set<Passkey>();
    public DbSet<ParticipanteSesion> ParticipantesSesion => Set<ParticipanteSesion>();
    public DbSet<SesionUsuario> Sesiones => Set<SesionUsuario>();
    public DbSet<Alerta> Alertas => Set<Alerta>();
    public DbSet<CodigoRecuperacion> CodigosRecuperacion => Set<CodigoRecuperacion>();
    public DbSet<TokenLargaDuracion> TokensLargaDuracion => Set<TokenLargaDuracion>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<DateTime>().HaveConversion<UtcConverter>();
        builder.Properties<NombreUsuario>().HaveConversion<NombreUsuarioConverter>().HaveMaxLength(NombreUsuario.LongitudMaxima);
        builder.Properties<Email>().HaveConversion<EmailConverter>().HaveMaxLength(Email.LongitudMaxima);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Rol>(e =>
        {
            e.ToTable("roles");
            e.Property(x => x.Nombre).HasMaxLength(50);
            e.Property(x => x.Descripcion).HasMaxLength(255);
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        model.Entity<Objeto>(e =>
        {
            e.ToTable("objetos");
            e.HasKey(x => x.Id);
            e.HasAlternateKey(x => x.Guid);
            e.Property(x => x.Empresa).HasMaxLength(Objeto.EmpresaMaximo);
            e.Property(x => x.Sistema).HasMaxLength(Objeto.SistemaMaximo);
            e.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerGuid).OnDelete(DeleteBehavior.SetNull);
        });

        model.Entity<Usuario>(e =>
        {
            e.ToTable("usuarios");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.PasswordHash).HasMaxLength(255);
            e.Property(x => x.ApiSecretHash).HasMaxLength(64);
            e.Property(x => x.TotpSecreto).HasMaxLength(512);
            e.Property(x => x.SecurityStamp).IsConcurrencyToken();
            e.HasIndex(x => x.NombreUsuario).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.ApiSecretHash).IsUnique();
            e.HasOne(x => x.Objeto).WithOne().HasForeignKey<Usuario>(x => x.ObjectId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Rol).WithMany().HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<HistoricoPassword>(e =>
        {
            e.ToTable("historico_passwords");
            e.Property(x => x.PasswordHash).HasMaxLength(255);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioGuid).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<EventoAuditoria>(e =>
        {
            e.ToTable("auditoria");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Ip).HasMaxLength(45);
            e.Property(x => x.Dispositivo).HasMaxLength(255);
            e.Property(x => x.Detalle).HasMaxLength(EventoAuditoria.DetalleMaximo);
            e.Property(x => x.Sello).HasMaxLength(64);
        });

        model.Entity<CadenaAuditoria>(e =>
        {
            e.ToTable("auditoria_cadena");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Sello).HasMaxLength(64);
            e.Property(x => x.Clave).HasMaxLength(1024);
        });

        model.Entity<RolAplicacion>(e =>
        {
            e.ToTable("roles_aplicacion");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.ClienteId).HasMaxLength(100);
            e.Property(x => x.Nombre).HasMaxLength(RolAplicacion.NombreMaximo);
            e.HasIndex(x => new { x.ClienteId, x.Nombre }).IsUnique();
        });

        model.Entity<AsignacionRol>(e =>
        {
            e.ToTable("usuarios_roles_aplicacion");
            e.HasKey(x => new { x.UsuarioGuid, x.RolGuid });
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioGuid).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<RolAplicacion>().WithMany().HasForeignKey(x => x.RolGuid).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<ParticipanteSesion>(e =>
        {
            e.ToTable("sesiones_clientes");
            e.HasKey(x => new { x.SesionGuid, x.ClienteId });
            e.Property(x => x.ClienteId).HasMaxLength(100);
            e.HasOne<SesionUsuario>().WithMany().HasForeignKey(x => x.SesionGuid).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Passkey>(e =>
        {
            e.ToTable("passkeys");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.Nombre).HasMaxLength(Passkey.NombreMaximo);
            e.Property(x => x.CredencialId).HasMaxLength(1023);
            e.Property(x => x.ClavePublica).HasMaxLength(2048);
            e.HasIndex(x => x.CredencialId).IsUnique();
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioGuid).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<SesionUsuario>(e =>
        {
            e.ToTable("sesiones");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.Cliente).HasMaxLength(100);
            e.Property(x => x.Ip).HasMaxLength(45);
            e.Property(x => x.Red).HasMaxLength(50);
            e.Property(x => x.UserAgent).HasMaxLength(255);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioGuid).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<TokenLargaDuracion>(e =>
        {
            e.ToTable("tokens_larga_duracion");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.Nombre).HasMaxLength(TokenLargaDuracion.NombreMaximo);
            e.Property(x => x.Api).HasMaxLength(100);
            e.Property(x => x.Hash).HasMaxLength(64);
            e.HasIndex(x => x.Hash).IsUnique();
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioGuid).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Alerta>(e =>
        {
            e.ToTable("alertas");
            e.Property(x => x.Ip).HasMaxLength(45);
            e.Property(x => x.Detalle).HasMaxLength(Alerta.DetalleMaximo);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioGuid).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<CodigoRecuperacion>(e =>
        {
            e.ToTable("codigos_recuperacion");
            e.Property(x => x.CodigoHash).HasMaxLength(64);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioGuid).OnDelete(DeleteBehavior.Cascade);
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ActualizarFechas();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        ActualizarFechas();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }

    private void ActualizarFechas()
    {
        var ahora = DateTime.UtcNow;
        foreach (var entrada in ChangeTracker.Entries<IFechable>())
        {
            if (entrada.State == EntityState.Added) entrada.Property(nameof(IFechable.FechaCreado)).CurrentValue = ahora;
            if (entrada.State is EntityState.Added or EntityState.Modified) entrada.Property(nameof(IFechable.FechaModificado)).CurrentValue = ahora;
        }
    }

    /// <summary>MySQL no guarda la zona horaria: se escribe en UTC y se marca como UTC al leer.</summary>
    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private sealed class NombreUsuarioConverter() : ValueConverter<NombreUsuario, string>(v => v.Valor, v => NombreUsuario.Restaurar(v));
    private sealed class EmailConverter() : ValueConverter<Email, string>(v => v.Valor, v => Email.Restaurar(v));
}

using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Sso.Domain;
using Sso.Domain.Organizacion;

namespace Artifact.Sso.MySql.Context;

/// <summary>El esquema lo crean los scripts de Migrations/Scripts, no las migraciones de EF.</summary>
public class SsoDbContext(DbContextOptions<SsoDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<Objeto> Objetos => Set<Objeto>();
    public DbSet<TipoObjeto> TiposObjeto => Set<TipoObjeto>();
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<Aplicacion> Aplicaciones => Set<Aplicacion>();
    public DbSet<EmpresaAplicacion> EmpresasAplicaciones => Set<EmpresaAplicacion>();
    public DbSet<Acceso> Accesos => Set<Acceso>();
    public DbSet<ProveedorSso> ProveedoresSso => Set<ProveedorSso>();
    public DbSet<IdentidadSso> IdentidadesSso => Set<IdentidadSso>();
    public DbSet<TokenSso> TokensSso => Set<TokenSso>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<PermisoRegistrado> Permisos => Set<PermisoRegistrado>();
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
        builder
            .Properties<IdentificadorFiscal>()
            .HaveConversion<IdentificadorFiscalConverter>()
            .HaveMaxLength(IdentificadorFiscal.LongitudMaxima);
        // Por su nombre: el número de un enum depende del orden en que se escribió.
        builder.Properties<CodigoRol>().HaveConversion<string>().HaveMaxLength(50);
        builder.Properties<Permiso>().HaveConversion<string>().HaveMaxLength(50);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        ConfigurarRoles(model);
        ConfigurarOrganizacion(model);
        ConfigurarProveedores(model);

        model.Entity<Usuario>(e =>
        {
            e.ToTable("usuarios");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.EmpresaSolicitada).HasMaxLength(Empresa.RazonSocialMaximo);
            e.Property(x => x.PasswordHash).HasMaxLength(255);
            e.Property(x => x.ApiSecretHash).HasMaxLength(64);
            e.Property(x => x.TotpSecreto).HasMaxLength(512);
            e.Property(x => x.SecurityStamp).IsConcurrencyToken();
            e.HasIndex(x => x.NombreUsuario).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.ApiSecretHash).IsUnique();
            e.HasOne(x => x.Objeto).WithOne().HasForeignKey<Usuario>(x => x.ObjetoGuid).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Rol).WithMany().HasForeignKey(x => x.RolGuid).OnDelete(DeleteBehavior.Restrict);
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

    private static void ConfigurarRoles(ModelBuilder model)
    {
        model.Entity<Rol>(e =>
        {
            e.ToTable("roles");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.Nombre).HasMaxLength(50);
            e.Property(x => x.Descripcion).HasMaxLength(255);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasIndex(x => x.Nombre).IsUnique();
            e.HasMany(x => x.Permisos)
                .WithMany()
                .UsingEntity<RolPermiso>(
                    r => r.HasOne<PermisoRegistrado>().WithMany().HasForeignKey(x => x.PermisoGuid),
                    r => r.HasOne<Rol>().WithMany().HasForeignKey(x => x.RolGuid),
                    r => r.ToTable("roles_permisos").HasKey(x => new { x.RolGuid, x.PermisoGuid })
                );
        });

        model.Entity<PermisoRegistrado>(e =>
        {
            e.ToTable("permisos");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.Descripcion).HasMaxLength(255);
            e.HasIndex(x => x.Codigo).IsUnique();
        });
    }

    private static void ConfigurarOrganizacion(ModelBuilder model)
    {
        model.Entity<TipoObjeto>(e =>
        {
            e.ToTable("tipos_objeto");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.Codigo).HasMaxLength(50);
            e.Property(x => x.Nombre).HasMaxLength(100);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasMany(x => x.Padres).WithOne().HasForeignKey(x => x.TipoGuid).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<PadrePermitido>(e =>
        {
            e.ToTable("tipos_objeto_padres");
            e.HasKey(x => new { x.TipoGuid, x.PadreGuid });
            e.HasOne<TipoObjeto>().WithMany().HasForeignKey(x => x.PadreGuid).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Objeto>(e =>
        {
            e.ToTable("objetos");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.Nombre).HasMaxLength(Objeto.NombreMaximo);
            e.Property(x => x.Sistema).HasMaxLength(Objeto.SistemaMaximo);
            e.HasOne(x => x.Tipo).WithMany().HasForeignKey(x => x.TipoGuid).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Padre).WithMany().HasForeignKey(x => x.PadreGuid).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerGuid).OnDelete(DeleteBehavior.SetNull);
            e.Ignore(x => x.EmpresaMasCercana);
        });

        model.Entity<Empresa>(e =>
        {
            e.ToTable("empresas");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.RazonSocial).HasMaxLength(Empresa.RazonSocialMaximo);
            e.HasIndex(x => x.IdentificadorFiscal).IsUnique();
            e.HasOne(x => x.Objeto).WithOne().HasForeignKey<Empresa>(x => x.ObjetoGuid).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Acceso>(e =>
        {
            e.ToTable("accesos");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.HasIndex(x => new
                {
                    x.UsuarioGuid,
                    x.ObjetoGuid,
                    x.RolGuid,
                })
                .IsUnique();
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioGuid).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Objeto).WithMany().HasForeignKey(x => x.ObjetoGuid).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Rol).WithMany().HasForeignKey(x => x.RolGuid).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Aplicacion>(e =>
        {
            e.ToTable("aplicaciones");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.Nombre).HasMaxLength(Aplicacion.NombreMaximo);
            e.Property(x => x.ClientId).HasMaxLength(100);
            e.HasIndex(x => x.ClientId).IsUnique();
        });

        model.Entity<EmpresaAplicacion>(e =>
        {
            e.ToTable("empresas_aplicaciones");
            e.HasKey(x => new { x.EmpresaGuid, x.AplicacionGuid });
            e.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaGuid).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Aplicacion>().WithMany().HasForeignKey(x => x.AplicacionGuid).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigurarProveedores(ModelBuilder model)
    {
        model.Entity<ProveedorSso>(e =>
        {
            e.ToTable("proveedores_sso");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.Issuer).HasMaxLength(ProveedorSso.IssuerMaximo);
            e.Property(x => x.ClientId).HasMaxLength(ProveedorSso.ClientIdMaximo);
            e.HasIndex(x => x.Issuer).IsUnique();
            e.HasOne(x => x.Objeto).WithOne().HasForeignKey<ProveedorSso>(x => x.ObjetoGuid).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<IdentidadSso>(e =>
        {
            e.ToTable("identidades_sso");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.Subject).HasMaxLength(IdentidadSso.SubjectMaximo);
            e.HasIndex(x => new { x.ProveedorGuid, x.Subject }).IsUnique();
            e.HasOne(x => x.Objeto).WithMany().HasForeignKey(x => x.ObjetoGuid).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Proveedor).WithMany().HasForeignKey(x => x.ProveedorGuid).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<TokenSso>(e =>
        {
            e.ToTable("tokens_sso");
            e.HasKey(x => x.Guid);
            e.Property(x => x.Guid).ValueGeneratedNever();
            e.Property(x => x.Hash).HasMaxLength(64);
            e.HasIndex(x => x.Hash).IsUnique();
            e.HasOne(x => x.Identidad).WithMany().HasForeignKey(x => x.IdentidadGuid).OnDelete(DeleteBehavior.Cascade);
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
            if (entrada.State == EntityState.Added)
                entrada.Property(nameof(IFechable.FechaCreado)).CurrentValue = ahora;
            if (entrada.State is EntityState.Added or EntityState.Modified)
                entrada.Property(nameof(IFechable.FechaModificado)).CurrentValue = ahora;
        }
    }

    /// <summary>MySQL no guarda la zona horaria: se escribe en UTC y se marca como UTC al leer.</summary>
    private sealed class UtcConverter()
        : ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc)
        );

    private sealed class NombreUsuarioConverter() : ValueConverter<NombreUsuario, string>(v => v.Valor, v => NombreUsuario.Restaurar(v));

    private sealed class IdentificadorFiscalConverter()
        : ValueConverter<IdentificadorFiscal, string>(v => v.Valor, v => IdentificadorFiscal.Restaurar(v));

    private sealed class EmailConverter() : ValueConverter<Email, string>(v => v.Valor, v => Email.Restaurar(v));
}

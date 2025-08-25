using Microsoft.EntityFrameworkCore;
using SistemaPermisos.Models;

namespace SistemaPermisos.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Permiso> Permisos { get; set; }
        public DbSet<OmisionMarca> OmisionesMarca { get; set; }
        public DbSet<ReporteDano> ReportesDano { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<UserPermission> UserPermissions { get; set; }
        public DbSet<PasswordReset> PasswordResets { get; set; }
        public DbSet<TwoFactorAuth> TwoFactorAuths { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuración de Usuario
            modelBuilder.Entity<Usuario>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Email).IsUnique();
                entity.HasIndex(e => e.NombreUsuario).IsUnique();

                entity.Property(e => e.NombreUsuario).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
                entity.Property(e => e.PasswordHash).IsRequired().HasMaxLength(255);
                entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Apellido).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Rol).IsRequired().HasMaxLength(20).HasDefaultValue("Docente");
                entity.Property(e => e.Activo).HasDefaultValue(true);
                entity.Property(e => e.FechaCreacion).HasDefaultValueSql("GETDATE()");
            });

            // Configuración de Permiso
            modelBuilder.Entity<Permiso>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.TipoPermiso).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Motivo).IsRequired().HasMaxLength(500);
                entity.Property(e => e.Estado).HasMaxLength(20).HasDefaultValue("Pendiente");
                entity.Property(e => e.FechaSolicitud).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.ComentarioResolucion).HasMaxLength(500);
                entity.Property(e => e.ArchivoAdjunto).HasMaxLength(255);

                entity.HasOne(d => d.Usuario)
                    .WithMany(p => p.Permisos)
                    .HasForeignKey(d => d.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.ResueltoPor)
                    .WithMany()
                    .HasForeignKey(d => d.ResueltoPorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configuración de OmisionMarca
            modelBuilder.Entity<OmisionMarca>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.TipoOmision).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Motivo).IsRequired().HasMaxLength(500);
                entity.Property(e => e.Estado).HasMaxLength(20).HasDefaultValue("Pendiente");
                entity.Property(e => e.FechaSolicitud).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.ComentarioResolucion).HasMaxLength(500);
                entity.Property(e => e.ArchivoAdjunto).HasMaxLength(255);

                entity.HasOne(d => d.Usuario)
                    .WithMany(p => p.Omisiones)
                    .HasForeignKey(d => d.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.ResueltoPor)
                    .WithMany()
                    .HasForeignKey(d => d.ResueltoPorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configuración de ReporteDano
            modelBuilder.Entity<ReporteDano>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.TipoDano).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(1000);
                entity.Property(e => e.Ubicacion).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Prioridad).HasMaxLength(20).HasDefaultValue("Media");
                entity.Property(e => e.Estado).HasMaxLength(20).HasDefaultValue("Reportado");
                entity.Property(e => e.FechaReporte).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.ComentarioResolucion).HasMaxLength(500);
                entity.Property(e => e.ArchivoAdjunto).HasMaxLength(255);
                entity.Property(e => e.CostoEstimado).HasColumnType("decimal(10,2)");

                entity.HasOne(d => d.Usuario)
                    .WithMany(p => p.Reportes)
                    .HasForeignKey(d => d.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.ResueltoPor)
                    .WithMany()
                    .HasForeignKey(d => d.ResueltoPorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configuración de AuditLog
            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Accion).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Entidad).IsRequired().HasMaxLength(100);
                entity.Property(e => e.ValoresAnteriores).HasMaxLength(1000);
                entity.Property(e => e.ValoresNuevos).HasMaxLength(1000);
                entity.Property(e => e.Fecha).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.DireccionIP).HasMaxLength(45);
                entity.Property(e => e.UserAgent).HasMaxLength(500);

                entity.HasOne(d => d.Usuario)
                    .WithMany(p => p.AuditLogs)
                    .HasForeignKey(d => d.UsuarioId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Configuración de UserPermission
            modelBuilder.Entity<UserPermission>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Permission).IsRequired().HasMaxLength(100);
                entity.Property(e => e.IsGranted).HasDefaultValue(false);
                entity.Property(e => e.GrantedAt).HasDefaultValueSql("GETDATE()");

                entity.HasOne(d => d.Usuario)
                    .WithMany(p => p.UserPermissions)
                    .HasForeignKey(d => d.UsuarioId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => new { e.UsuarioId, e.Permission }).IsUnique();
            });

            // Configuración de PasswordReset
            modelBuilder.Entity<PasswordReset>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Token).IsRequired().HasMaxLength(255);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.IsUsed).HasDefaultValue(false);

                entity.HasOne(d => d.Usuario)
                    .WithMany()
                    .HasForeignKey(d => d.UsuarioId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.Token).IsUnique();
            });

            // Configuración de TwoFactorAuth
            modelBuilder.Entity<TwoFactorAuth>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Code).IsRequired().HasMaxLength(10);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.IsUsed).HasDefaultValue(false);

                entity.HasOne(d => d.Usuario)
                    .WithMany()
                    .HasForeignKey(d => d.UsuarioId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}

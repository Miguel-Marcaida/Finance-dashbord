using FinanceDashboard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceDashboard.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Transaccion> Transacciones => Set<Transaccion>();
    public DbSet<Presupuesto> Presupuestos => Set<Presupuesto>();
    public DbSet<Auditoria> Auditorias => Set<Auditoria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigurarUsuario(modelBuilder);
        ConfigurarCategoria(modelBuilder);
        ConfigurarTransaccion(modelBuilder);
        ConfigurarPresupuesto(modelBuilder);
        ConfigurarAuditoria(modelBuilder);
    }

    private static void ConfigurarUsuario(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("usuarios");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            entity.Property(e => e.PasswordHash).HasColumnName("password_hash").IsRequired();
            entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(150).IsRequired();
            entity.Property(e => e.FechaAlta)
                .HasColumnName("fecha_alta")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.HasIndex(e => e.Email).IsUnique();
        });
    }

    private static void ConfigurarCategoria(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.ToTable("categorias", t =>
            {
                t.HasCheckConstraint("CK_Categorias_Tipo", "tipo IN ('ingreso', 'egreso')");
            });

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");
            entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(100).IsRequired();
            entity.Property(e => e.Tipo).HasColumnName("tipo").HasMaxLength(20).IsRequired();

            entity.HasIndex(e => new { e.UsuarioId, e.Nombre, e.Tipo }).IsUnique();

            entity.HasOne(e => e.Usuario)
                .WithMany(u => u.Categorias)
                .HasForeignKey(e => e.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurarTransaccion(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Transaccion>(entity =>
        {
            entity.ToTable("transacciones", t =>
            {
                t.HasCheckConstraint("CK_Transacciones_Monto", "monto > 0");
                t.HasCheckConstraint("CK_Transacciones_Tipo", "tipo IN ('ingreso', 'egreso')");
                t.HasCheckConstraint("CK_Transacciones_Origen", "origen IN ('manual', 'ia')");
                t.HasCheckConstraint("CK_Transacciones_Estado", "estado IN ('confirmado', 'pendiente')");
            });

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");
            entity.Property(e => e.CategoriaId).HasColumnName("categoria_id");
            entity.Property(e => e.Tipo).HasColumnName("tipo").HasMaxLength(20).IsRequired();
            entity.Property(e => e.Monto)
                .HasColumnName("monto")
                .HasPrecision(18, 2)
                .IsRequired();
            entity.Property(e => e.Fecha)
                .HasColumnName("fecha")
                .HasColumnType("date")
                .IsRequired();
            entity.Property(e => e.Descripcion).HasColumnName("descripcion").HasMaxLength(300).IsRequired();
            entity.Property(e => e.Origen).HasColumnName("origen").HasMaxLength(20).IsRequired();
            entity.Property(e => e.Estado).HasColumnName("estado").HasMaxLength(20).IsRequired();
            entity.Property(e => e.FechaCreacion)
                .HasColumnName("fecha_creacion")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.HasIndex(e => new { e.UsuarioId, e.Fecha });
            entity.HasIndex(e => new { e.UsuarioId, e.CategoriaId });

            entity.HasOne(e => e.Usuario)
                .WithMany(u => u.Transacciones)
                .HasForeignKey(e => e.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Categoria)
                .WithMany(c => c.Transacciones)
                .HasForeignKey(e => e.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurarPresupuesto(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Presupuesto>(entity =>
        {
            entity.ToTable("presupuestos", t =>
            {
                t.HasCheckConstraint("CK_Presupuestos_MontoLimite", "monto_limite > 0");
                t.HasCheckConstraint("CK_Presupuestos_Mes", "mes BETWEEN 1 AND 12");
                t.HasCheckConstraint("CK_Presupuestos_Anio", "anio BETWEEN 2000 AND 2100");
            });

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");
            entity.Property(e => e.CategoriaId).HasColumnName("categoria_id");
            entity.Property(e => e.MontoLimite)
                .HasColumnName("monto_limite")
                .HasPrecision(18, 2)
                .IsRequired();
            entity.Property(e => e.Mes).HasColumnName("mes");
            entity.Property(e => e.Anio).HasColumnName("anio");

            entity.HasIndex(e => new { e.UsuarioId, e.CategoriaId, e.Mes, e.Anio }).IsUnique();

            entity.HasOne(e => e.Usuario)
                .WithMany(u => u.Presupuestos)
                .HasForeignKey(e => e.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Categoria)
                .WithMany(c => c.Presupuestos)
                .HasForeignKey(e => e.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurarAuditoria(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Auditoria>(entity =>
        {
            entity.ToTable("auditorias", t =>
            {
                t.HasCheckConstraint("CK_Auditorias_Accion", "accion IN ('crear', 'editar', 'borrar')");
            });

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.TransaccionId).HasColumnName("transaccion_id");
            entity.Property(e => e.Accion).HasColumnName("accion").HasMaxLength(20).IsRequired();
            entity.Property(e => e.Detalle).HasColumnName("detalle").HasMaxLength(500).IsRequired();
            entity.Property(e => e.Fecha)
                .HasColumnName("fecha")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.HasIndex(e => e.TransaccionId);

            entity.HasOne(e => e.Transaccion)
                .WithMany(t => t.Auditorias)
                .HasForeignKey(e => e.TransaccionId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
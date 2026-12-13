using CompiladorEsquemasBD.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace CompiladorEsquemasBD.Web.Data;

/// <summary>
/// Contexto de base de datos de la aplicación (SQLite por defecto o SQL Server).
/// Tablas: EsquemasBD 1—N Compilaciones 1—N TablasGeneradas.
/// </summary>
public class CompiladorDbContext : DbContext
{
    public CompiladorDbContext(DbContextOptions<CompiladorDbContext> opciones) : base(opciones)
    {
    }

    public DbSet<EsquemaBD> Esquemas => Set<EsquemaBD>();

    public DbSet<Compilacion> Compilaciones => Set<Compilacion>();

    public DbSet<TablaGenerada> TablasGeneradas => Set<TablaGenerada>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<EsquemaBD>(entidad =>
        {
            entidad.ToTable("EsquemasBD");
            entidad.HasIndex(e => e.Nombre).IsUnique();
        });

        modelBuilder.Entity<Compilacion>(entidad =>
        {
            entidad.ToTable("Compilaciones");
            entidad.HasOne(c => c.EsquemaBD)
                .WithMany(e => e.Compilaciones)
                .HasForeignKey(c => c.EsquemaBDId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TablaGenerada>(entidad =>
        {
            entidad.ToTable("TablasGeneradas");
            entidad.HasOne(t => t.Compilacion)
                .WithMany(c => c.Tablas)
                .HasForeignKey(t => t.CompilacionId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

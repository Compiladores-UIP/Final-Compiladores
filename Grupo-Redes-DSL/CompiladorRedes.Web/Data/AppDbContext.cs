using CompiladorRedes.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CompiladorRedes.Web.Data;

public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<NetworkProfile> NetworkProfiles => Set<NetworkProfile>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<InterfaceDefinition> InterfaceDefinitions => Set<InterfaceDefinition>();
    public DbSet<RouteDefinition> RouteDefinitions => Set<RouteDefinition>();
    public DbSet<GeneratedConfiguration> GeneratedConfigurations => Set<GeneratedConfiguration>();
    public DbSet<CompilationError> CompilationErrors => Set<CompilationError>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<NetworkProfile>().HasIndex(p => p.Name).IsUnique();

        // Un perfil con dispositivos no se puede borrar (integridad referencial).
        b.Entity<Device>().HasOne(d => d.NetworkProfile).WithMany(p => p.Devices)
            .HasForeignKey(d => d.NetworkProfileId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Device>().HasIndex(d => new { d.NetworkProfileId, d.Name }).IsUnique();

        b.Entity<InterfaceDefinition>().HasIndex(i => new { i.DeviceId, i.Name }).IsUnique();

        // El historial de compilaciones se conserva aunque se elimine el dispositivo.
        b.Entity<GeneratedConfiguration>().HasOne(g => g.Device).WithMany()
            .HasForeignKey(g => g.DeviceId).OnDelete(DeleteBehavior.SetNull);
    }
}

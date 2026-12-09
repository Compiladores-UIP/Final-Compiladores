using Microsoft.EntityFrameworkCore;

namespace Forja.Api.Data;

public class ResourceDefinition
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Source { get; set; } = "";
    public string Route { get; set; } = "";
    public string Status { get; set; } = "Borrador";
    public int Version { get; set; } = 1;
    public int? PublishedCompilationId { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<FieldDefinition> Fields { get; set; } = [];
    public List<EndpointDefinition> Endpoints { get; set; } = [];
    public List<SourceVersion> Sources { get; set; } = [];
    public List<Compilation> Compilations { get; set; } = [];
}
public class FieldDefinition
{
    public int Id { get; set; }
    public int ResourceDefinitionId { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
}
public class EndpointDefinition
{
    public int Id { get; set; }
    public int ResourceDefinitionId { get; set; }
    public string Method { get; set; } = "";
    public string Path { get; set; } = "";
}
public class SourceVersion
{
    public int Id { get; set; }
    public int ResourceDefinitionId { get; set; }
    public int Version { get; set; }
    public string Source { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class Compilation
{
    public int Id { get; set; }
    public int ResourceDefinitionId { get; set; }
    public int SourceVersion { get; set; }
    public string Source { get; set; } = "";
    public string State { get; set; } = "Compilando";
    public string Diagnostics { get; set; } = "";
    public string ResultJson { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<GeneratedArtifact> Artifacts { get; set; } = [];
}
public class GeneratedArtifact
{
    public int Id { get; set; }
    public int CompilationId { get; set; }
    public string Name { get; set; } = "";
    public string Content { get; set; } = "";
}
public class StudioDb(DbContextOptions<StudioDb> options) : DbContext(options)
{
    public DbSet<ResourceDefinition> Resources => Set<ResourceDefinition>();
    public DbSet<FieldDefinition> Fields => Set<FieldDefinition>();
    public DbSet<EndpointDefinition> Endpoints => Set<EndpointDefinition>();
    public DbSet<SourceVersion> Sources => Set<SourceVersion>();
    public DbSet<Compilation> Compilations => Set<Compilation>();
    public DbSet<GeneratedArtifact> Artifacts => Set<GeneratedArtifact>();
    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<ResourceDefinition>().Property(x => x.Name).HasMaxLength(64);
        m.Entity<ResourceDefinition>().HasIndex(x => x.Name).IsUnique();
        m.Entity<ResourceDefinition>().Property(x => x.Route).HasMaxLength(100);
        m.Entity<ResourceDefinition>().HasIndex(x => x.Route).IsUnique();
        m.Entity<ResourceDefinition>().Property(x => x.Version).IsConcurrencyToken();
        m.Entity<FieldDefinition>().Property(x => x.Name).HasMaxLength(64);
        m.Entity<FieldDefinition>().Property(x => x.Type).HasMaxLength(20);
        m.Entity<FieldDefinition>().HasIndex(x => new {x.ResourceDefinitionId, x.Name}).IsUnique();
        m.Entity<EndpointDefinition>().Property(x => x.Method).HasMaxLength(10);
        m.Entity<EndpointDefinition>().Property(x => x.Path).HasMaxLength(150);
        m.Entity<EndpointDefinition>().HasIndex(x => new {x.Method, x.Path}).IsUnique();
        m.Entity<SourceVersion>().HasIndex(x => new {x.ResourceDefinitionId, x.Version}).IsUnique();
        m.Entity<GeneratedArtifact>().Property(x => x.Name).HasMaxLength(250);
        m.Entity<GeneratedArtifact>().HasIndex(x => new {x.CompilationId, x.Name}).IsUnique();
    }
}

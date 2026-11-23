using System.ComponentModel.DataAnnotations;

namespace CompiladorRedes.Web.Models;

public class NetworkProfile
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio"), StringLength(80)]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Device> Devices { get; set; } = new();
}

public class Device
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio"), StringLength(40)]
    [RegularExpression(@"^[A-Za-z][A-Za-z0-9_-]*$", ErrorMessage = "Debe empezar con letra y usar solo letras, números, - o _")]
    [Display(Name = "Nombre del dispositivo")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Perfil de red")]
    public int NetworkProfileId { get; set; }
    public NetworkProfile? NetworkProfile { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<InterfaceDefinition> Interfaces { get; set; } = new();
    public List<RouteDefinition> Routes { get; set; } = new();
}

public class InterfaceDefinition
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public Device? Device { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio"), StringLength(30)]
    [RegularExpression(@"^[A-Za-z]+[0-9]+(/[0-9]+)*$", ErrorMessage = "Formato válido: G0/0, Gi0/0/1, Fa0/1, Lo0")]
    [Display(Name = "Interfaz")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "La IP es obligatoria"), StringLength(15)]
    [Display(Name = "Dirección IP")]
    public string IpAddress { get; set; } = string.Empty;

    [Range(1, 32, ErrorMessage = "El prefijo va de 1 a 32")]
    [Display(Name = "Prefijo (/)")]
    public int PrefixLength { get; set; } = 24;

    [StringLength(100)]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    [Display(Name = "Apagada (shutdown)")]
    public bool IsShutdown { get; set; }
}

public class RouteDefinition
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public Device? Device { get; set; }

    [Required(ErrorMessage = "La red destino es obligatoria"), StringLength(15)]
    [Display(Name = "Red destino")]
    public string Network { get; set; } = string.Empty;

    [Range(0, 32, ErrorMessage = "El prefijo va de 0 a 32")]
    [Display(Name = "Prefijo (/)")]
    public int PrefixLength { get; set; }

    [Required(ErrorMessage = "El gateway es obligatorio"), StringLength(15)]
    [Display(Name = "Gateway (siguiente salto)")]
    public string NextHop { get; set; } = string.Empty;
}

/// <summary>Registro de cada ejecución del compilador (exitosa o con errores).</summary>
public class GeneratedConfiguration
{
    public int Id { get; set; }
    public int? DeviceId { get; set; }
    public Device? Device { get; set; }

    [StringLength(200)] public string DeviceNames { get; set; } = string.Empty;
    public string SourceCode { get; set; } = string.Empty;
    public string CiscoConfig { get; set; } = string.Empty;
    public string JsonConfig { get; set; } = string.Empty;
    public bool Success { get; set; }
    [StringLength(256)] public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<CompilationError> Errors { get; set; } = new();
}

public class CompilationError
{
    public int Id { get; set; }
    public int GeneratedConfigurationId { get; set; }
    public GeneratedConfiguration? GeneratedConfiguration { get; set; }

    [StringLength(20)] public string Phase { get; set; } = string.Empty;
    public int Line { get; set; }
    [StringLength(500)] public string Message { get; set; } = string.Empty;
}

public class AuditLog
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    [StringLength(256)] public string UserName { get; set; } = string.Empty;
    [StringLength(30)] public string Action { get; set; } = string.Empty;
    [StringLength(40)] public string Entity { get; set; } = string.Empty;
    [StringLength(20)] public string? EntityId { get; set; }
    [StringLength(500)] public string? Detail { get; set; }

    public static AuditLog Of(string user, string action, string entity, string? entityId, string? detail) => new()
    {
        UserName = user,
        Action = action,
        Entity = entity,
        EntityId = entityId,
        Detail = detail is { Length: > 500 } ? detail[..500] : detail,
    };
}

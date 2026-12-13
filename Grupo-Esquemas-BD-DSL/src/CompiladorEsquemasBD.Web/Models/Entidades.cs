using System.ComponentModel.DataAnnotations;

namespace CompiladorEsquemasBD.Web.Models;

/// <summary>Estados posibles de un esquema según su última compilación.</summary>
public static class EstadosEsquema
{
    public const string SinCompilar = "Sin compilar";
    public const string Exitosa = "Exitosa";
    public const string ConAdvertencias = "Con advertencias";
    public const string ConErrores = "Con errores";
}

/// <summary>
/// Esquema de base de datos escrito en EsquemaDSL. Es la entidad principal del
/// CRUD: se crea, consulta, edita, elimina y compila desde la aplicación web.
/// </summary>
public class EsquemaBD
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre admite como máximo 100 caracteres.")]
    [Display(Name = "Nombre")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "La descripción admite como máximo 500 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [StringLength(100, ErrorMessage = "El autor admite como máximo 100 caracteres.")]
    [Display(Name = "Autor")]
    public string? Autor { get; set; }

    [Required(ErrorMessage = "El código fuente es obligatorio.")]
    [Display(Name = "Código fuente (EsquemaDSL)")]
    public string CodigoFuente { get; set; } = string.Empty;

    [StringLength(20)]
    [Display(Name = "Estado")]
    public string Estado { get; set; } = EstadosEsquema.SinCompilar;

    [Display(Name = "Creado")]
    public DateTime FechaCreacion { get; set; }

    [Display(Name = "Modificado")]
    public DateTime FechaModificacion { get; set; }

    [Display(Name = "Última compilación")]
    public DateTime? UltimaCompilacion { get; set; }

    public List<Compilacion> Compilaciones { get; set; } = new();
}

/// <summary>Registro histórico de cada compilación de un esquema.</summary>
public class Compilacion
{
    public int Id { get; set; }

    public int EsquemaBDId { get; set; }

    public EsquemaBD? EsquemaBD { get; set; }

    public DateTime Fecha { get; set; }

    public bool Exitosa { get; set; }

    [StringLength(100)]
    public string NombreBaseDatos { get; set; } = string.Empty;

    public int CantidadTokens { get; set; }

    public int CantidadErrores { get; set; }

    public int CantidadAdvertencias { get; set; }

    public int CantidadTablas { get; set; }

    public int CantidadRelaciones { get; set; }

    public int CantidadRestricciones { get; set; }

    public int CantidadIndices { get; set; }

    public double DuracionMs { get; set; }

    /// <summary>true si el script SQLite se ejecutó sin errores; null si no se generó script.</summary>
    public bool? EjecucionValidada { get; set; }

    /// <summary>Copia del código compilado (el esquema puede cambiar después).</summary>
    public string CodigoFuente { get; set; } = string.Empty;

    /// <summary>Script generado para el motor preferido del esquema.</summary>
    public string? ScriptGenerado { get; set; }

    [StringLength(20)]
    public string? MotorScript { get; set; }

    /// <summary>Diagnósticos (errores y advertencias) en texto, uno por línea.</summary>
    public string? Mensajes { get; set; }

    public List<TablaGenerada> Tablas { get; set; } = new();
}

/// <summary>Tabla producida por una compilación exitosa.</summary>
public class TablaGenerada
{
    public int Id { get; set; }

    public int CompilacionId { get; set; }

    public Compilacion? Compilacion { get; set; }

    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    public int Columnas { get; set; }

    [StringLength(300)]
    public string LlavePrimaria { get; set; } = string.Empty;

    public int LlavesForaneas { get; set; }

    public int Restricciones { get; set; }

    [StringLength(500)]
    public string? Referencias { get; set; }
}

public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}

using CompiladorEsquemasBD.Core;
using CompiladorEsquemasBD.Core.Errores;
using CompiladorEsquemasBD.Web.Models;
using CompiladorEsquemasBD.Web.Services;

namespace CompiladorEsquemasBD.Web.ViewModels;

/// <summary>Editor libre del compilador.</summary>
public class EditorViewModel
{
    public string Codigo { get; set; } = string.Empty;

    public string? Ejemplo { get; set; }

    /// <summary>Nombre opcional para guardar el código como esquema.</summary>
    public string? NombreGuardar { get; set; }

    public ResultadoCompleto? Resultado { get; set; }

    public IReadOnlyList<EjemploDsl> Ejemplos { get; set; } = Array.Empty<EjemploDsl>();

    /// <summary>Líneas con error, para marcarlas en el editor.</summary>
    public string LineasConError => Resultado is null
        ? string.Empty
        : string.Join(",", Resultado.Compilacion.Diagnosticos.Where(d => d.Severidad == Severidad.Error).Select(d => d.Linea).Distinct());
}

public class InicioViewModel
{
    public int TotalEsquemas { get; set; }

    public int TotalCompilaciones { get; set; }

    public int CompilacionesExitosas { get; set; }

    public int TotalTablas { get; set; }

    public double PorcentajeExito => TotalCompilaciones == 0 ? 0 : 100.0 * CompilacionesExitosas / TotalCompilaciones;

    public List<Compilacion> UltimasCompilaciones { get; set; } = new();
}

public class DetalleEsquemaViewModel
{
    public required EsquemaBD Esquema { get; init; }

    public List<Compilacion> Compilaciones { get; init; } = new();
}

public class DetalleCompilacionViewModel
{
    public required Compilacion Compilacion { get; init; }

    /// <summary>Resultado completo reconstruido al recompilar la copia del código.</summary>
    public required ResultadoCompleto Resultado { get; init; }
}

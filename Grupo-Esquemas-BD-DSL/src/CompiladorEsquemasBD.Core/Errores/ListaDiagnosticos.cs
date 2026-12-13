using System.Collections;

namespace CompiladorEsquemasBD.Core.Errores;

/// <summary>
/// Colector de diagnósticos compartido por todas las fases. Permite que el
/// compilador continúe después de un error (recuperación) y reporte varios
/// problemas en una sola compilación.
/// </summary>
public sealed class ListaDiagnosticos : IEnumerable<Diagnostico>
{
    /// <summary>Límite de errores para evitar cascadas interminables.</summary>
    public const int MaximoErrores = 100;

    private readonly List<Diagnostico> _items = new();

    public IReadOnlyList<Diagnostico> Items => _items;

    public int CantidadErrores => _items.Count(d => d.Severidad == Severidad.Error);

    public int CantidadAdvertencias => _items.Count(d => d.Severidad == Severidad.Advertencia);

    public bool TieneErrores => _items.Any(d => d.Severidad == Severidad.Error);

    public bool LimiteAlcanzado => CantidadErrores >= MaximoErrores;

    public bool TieneErroresEn(FaseCompilacion fase) =>
        _items.Any(d => d.Fase == fase && d.Severidad == Severidad.Error);

    public void Error(string codigo, FaseCompilacion fase, string mensaje, int linea, int columna, string? sugerencia = null)
    {
        if (LimiteAlcanzado) return;
        _items.Add(new Diagnostico(codigo, Severidad.Error, fase, mensaje, linea, columna, sugerencia));
    }

    public void Advertencia(string codigo, FaseCompilacion fase, string mensaje, int linea, int columna, string? sugerencia = null) =>
        _items.Add(new Diagnostico(codigo, Severidad.Advertencia, fase, mensaje, linea, columna, sugerencia));

    public void Informacion(string codigo, FaseCompilacion fase, string mensaje, int linea, int columna) =>
        _items.Add(new Diagnostico(codigo, Severidad.Informacion, fase, mensaje, linea, columna));

    /// <summary>Diagnósticos ordenados por posición en el código fuente.</summary>
    public IReadOnlyList<Diagnostico> Ordenados() =>
        _items.OrderBy(d => d.Linea).ThenBy(d => d.Columna).ThenBy(d => d.Severidad).ToList();

    public IEnumerator<Diagnostico> GetEnumerator() => _items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

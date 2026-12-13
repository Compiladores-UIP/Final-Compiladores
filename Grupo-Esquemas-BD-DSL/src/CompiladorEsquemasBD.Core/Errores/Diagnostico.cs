namespace CompiladorEsquemasBD.Core.Errores;

/// <summary>Fase del compilador en la que se detectó un diagnóstico.</summary>
public enum FaseCompilacion
{
    Lexico,
    Sintactico,
    Semantico,
    Generacion
}

/// <summary>Gravedad de un diagnóstico.</summary>
public enum Severidad
{
    Error,
    Advertencia,
    Informacion
}

/// <summary>
/// Mensaje producido por cualquier fase del compilador: errores (detienen la
/// generación), advertencias e información. Siempre indica línea y columna.
/// </summary>
public sealed record Diagnostico(
    string Codigo,
    Severidad Severidad,
    FaseCompilacion Fase,
    string Mensaje,
    int Linea,
    int Columna,
    string? Sugerencia = null)
{
    public string SeveridadTexto => Severidad switch
    {
        Severidad.Error => "Error",
        Severidad.Advertencia => "Advertencia",
        _ => "Información"
    };

    public string FaseTexto => Fase switch
    {
        FaseCompilacion.Lexico => "Léxico",
        FaseCompilacion.Sintactico => "Sintáctico",
        FaseCompilacion.Semantico => "Semántico",
        _ => "Generación"
    };

    public override string ToString()
    {
        var calificativo = FaseTexto.ToLowerInvariant();
        if (Severidad != Severidad.Error && calificativo.EndsWith('o')) calificativo = calificativo[..^1] + "a";
        var texto = $"[{Codigo}] {SeveridadTexto} {calificativo} en línea {Linea}, columna {Columna}: {Mensaje}";
        return Sugerencia is null ? texto : $"{texto} → {Sugerencia}";
    }
}

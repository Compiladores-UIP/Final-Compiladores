using CompiladorEsquemasBD.Core.AST;
using CompiladorEsquemasBD.Core.Errores;
using CompiladorEsquemasBD.Core.Generacion;
using CompiladorEsquemasBD.Core.Lexico;
using CompiladorEsquemasBD.Core.Modelo;
using CompiladorEsquemasBD.Core.Semantico;

namespace CompiladorEsquemasBD.Core;

public enum EstadoFase
{
    Exitosa,
    ConAdvertencias,
    ConErrores,
    Omitida
}

/// <summary>Resumen de una fase para mostrar el flujo del compilador.</summary>
public sealed record ResumenFase(string Nombre, EstadoFase Estado, double DuracionMs, string Detalle)
{
    public string EstadoTexto => Estado switch
    {
        EstadoFase.Exitosa => "Exitosa",
        EstadoFase.ConAdvertencias => "Con advertencias",
        EstadoFase.ConErrores => "Con errores",
        _ => "Omitida"
    };
}

/// <summary>Todo lo que produce una compilación: cada estructura intermedia y la salida.</summary>
public sealed class ResultadoCompilacion
{
    public required string CodigoFuente { get; init; }

    public IReadOnlyList<Token> Tokens { get; internal set; } = Array.Empty<Token>();

    public ProgramaNodo? Ast { get; internal set; }

    public TablaSimbolos? TablaSimbolos { get; internal set; }

    public ModeloEsquema? Modelo { get; internal set; }

    public IReadOnlyList<ArchivoGenerado> Archivos { get; internal set; } = Array.Empty<ArchivoGenerado>();

    public ListaDiagnosticos Diagnosticos { get; } = new();

    public List<ResumenFase> Fases { get; } = new();

    public double DuracionTotalMs { get; internal set; }

    public bool Exitosa => !Diagnosticos.TieneErrores && Modelo is not null;

    public int CantidadErrores => Diagnosticos.CantidadErrores;

    public int CantidadAdvertencias => Diagnosticos.CantidadAdvertencias;

    /// <summary>Relaciones (llaves foráneas) del esquema compilado.</summary>
    public IReadOnlyList<LlaveForaneaModelo> Relaciones => Modelo?.LlavesForaneas.ToList() ?? new List<LlaveForaneaModelo>();

    /// <summary>Árbol de sintaxis abstracta en texto.</summary>
    public string AstTexto => Ast is null ? string.Empty : ImpresorAst.Imprimir(Ast);

    /// <summary>Nombre de la carpeta raíz de los scripts generados.</summary>
    public string NombreProyecto => (Modelo?.Nombre ?? "Esquema") + "_scripts";

    /// <summary>Script del motor indicado (null si la compilación falló).</summary>
    public ArchivoGenerado? Script(MotorBd motor) => Archivos.FirstOrDefault(a => a.Ruta == GeneradorCodigo.Para(motor).Archivo);

    /// <summary>Tokens significativos (sin EOF), para tablas y métricas.</summary>
    public IEnumerable<Token> TokensSinFin => Tokens.Where(t => t.Tipo != TokenTipo.FinArchivo);
}

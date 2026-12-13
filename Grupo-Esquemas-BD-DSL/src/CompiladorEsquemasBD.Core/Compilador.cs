using System.Diagnostics;
using CompiladorEsquemasBD.Core.AST;
using CompiladorEsquemasBD.Core.Errores;
using CompiladorEsquemasBD.Core.Generacion;
using CompiladorEsquemasBD.Core.Lexico;
using CompiladorEsquemasBD.Core.Semantico;
using CompiladorEsquemasBD.Core.Sintactico;

namespace CompiladorEsquemasBD.Core;

/// <summary>
/// Fachada del compilador. Ejecuta el flujo completo:
/// código fuente → léxico → sintáctico (AST) → semántico (tabla de símbolos + RI) → generación de scripts SQL.
///
/// Política de errores:
///  - Los errores léxicos no detienen el análisis sintáctico (se reportan juntos).
///  - El análisis semántico solo se ejecuta sobre un AST sin errores léxicos ni sintácticos.
///  - La generación solo se ejecuta si no hay ningún error.
/// </summary>
public sealed class Compilador
{
    public ResultadoCompilacion Compilar(string codigoFuente)
    {
        var total = Stopwatch.StartNew();
        var resultado = new ResultadoCompilacion { CodigoFuente = codigoFuente ?? string.Empty };
        var diagnosticos = resultado.Diagnosticos;

        // ---------------- Fase 1: análisis léxico ----------------
        var reloj = Stopwatch.StartNew();
        resultado.Tokens = new AnalizadorLexico(resultado.CodigoFuente, diagnosticos).Analizar();
        var erroresLexicos = diagnosticos.TieneErroresEn(FaseCompilacion.Lexico);
        resultado.Fases.Add(new ResumenFase("Análisis léxico",
            erroresLexicos ? EstadoFase.ConErrores : EstadoFase.Exitosa, reloj.Elapsed.TotalMilliseconds,
            $"{N(resultado.TokensSinFin.Count(), "token reconocido", "tokens reconocidos")}, {N(Contar(diagnosticos, FaseCompilacion.Lexico), "error léxico", "errores léxicos")}"));

        // ---------------- Fase 2: análisis sintáctico ----------------
        reloj.Restart();
        resultado.Ast = new AnalizadorSintactico(resultado.Tokens, diagnosticos).Analizar();
        var erroresSintacticos = diagnosticos.TieneErroresEn(FaseCompilacion.Sintactico);
        resultado.Fases.Add(new ResumenFase("Análisis sintáctico (AST)",
            erroresSintacticos ? EstadoFase.ConErrores : EstadoFase.Exitosa, reloj.Elapsed.TotalMilliseconds,
            $"AST con {N(ImpresorAst.ContarNodos(resultado.Ast), "nodo", "nodos")}, {N(resultado.Ast.Tablas.Count, "tabla", "tablas")}, {N(Contar(diagnosticos, FaseCompilacion.Sintactico), "error sintáctico", "errores sintácticos")}"));

        // ---------------- Fase 3: análisis semántico ----------------
        if (erroresLexicos || erroresSintacticos)
        {
            resultado.Fases.Add(new ResumenFase("Análisis semántico", EstadoFase.Omitida, 0,
                "Omitido: primero corrija los errores léxicos y sintácticos"));
            resultado.Fases.Add(new ResumenFase("Generación de código", EstadoFase.Omitida, 0, "Omitida por errores previos"));
            resultado.DuracionTotalMs = total.Elapsed.TotalMilliseconds;
            return resultado;
        }

        reloj.Restart();
        var semantico = new AnalizadorSemantico(diagnosticos);
        resultado.Modelo = semantico.Analizar(resultado.Ast);
        resultado.TablaSimbolos = semantico.Tabla;
        var erroresSemanticos = diagnosticos.TieneErroresEn(FaseCompilacion.Semantico);
        var advertencias = diagnosticos.Count(d => d.Fase == FaseCompilacion.Semantico && d.Severidad == Severidad.Advertencia);
        resultado.Fases.Add(new ResumenFase("Análisis semántico",
            erroresSemanticos ? EstadoFase.ConErrores : advertencias > 0 ? EstadoFase.ConAdvertencias : EstadoFase.Exitosa,
            reloj.Elapsed.TotalMilliseconds,
            $"{N(semantico.Tabla.Cantidad, "símbolo", "símbolos")} en {N(semantico.Tabla.Ambitos.Count, "ámbito", "ámbitos")}, {N(Contar(diagnosticos, FaseCompilacion.Semantico), "error", "errores")}, {N(advertencias, "advertencia", "advertencias")}"));

        // ---------------- Fase 4: generación de código ----------------
        if (resultado.Modelo is null)
        {
            resultado.Fases.Add(new ResumenFase("Generación de código", EstadoFase.Omitida, 0, "Omitida por errores semánticos"));
            resultado.DuracionTotalMs = total.Elapsed.TotalMilliseconds;
            return resultado;
        }

        reloj.Restart();
        try
        {
            resultado.Archivos = GeneradorCodigo.Generar(resultado.Modelo);
            resultado.Fases.Add(new ResumenFase("Generación de código", EstadoFase.Exitosa, reloj.Elapsed.TotalMilliseconds,
                $"{resultado.Archivos.Count} archivos (4 motores SQL), {resultado.Archivos.Sum(a => a.Lineas)} líneas, {N(resultado.Modelo.LlavesForaneas.Count(), "relación", "relaciones")}"));
        }
        catch (Exception ex)
        {
            resultado.Modelo = null;
            diagnosticos.Error(CatalogoErrores.ErrorInternoGeneracion, FaseCompilacion.Generacion,
                $"Error interno al generar el código: {ex.Message}", 1, 1);
            resultado.Fases.Add(new ResumenFase("Generación de código", EstadoFase.ConErrores, reloj.Elapsed.TotalMilliseconds, ex.Message));
        }

        resultado.DuracionTotalMs = total.Elapsed.TotalMilliseconds;
        return resultado;
    }

    private static int Contar(ListaDiagnosticos diagnosticos, FaseCompilacion fase) =>
        diagnosticos.Count(d => d.Fase == fase && d.Severidad == Severidad.Error);

    /// <summary>Cantidad con el sustantivo en singular o plural.</summary>
    internal static string N(int cantidad, string singular, string plural) => $"{cantidad} {(cantidad == 1 ? singular : plural)}";
}

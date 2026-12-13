using CompiladorEsquemasBD.Core;
using CompiladorEsquemasBD.Core.Generacion;
using CompiladorEsquemasBD.Core.Modelo;
using CompiladorEsquemasBD.Web.Data;
using CompiladorEsquemasBD.Web.Models;

namespace CompiladorEsquemasBD.Web.Services;

/// <summary>Resultado completo para las vistas: las cuatro fases del compilador más la ejecución.</summary>
public sealed record ResultadoCompleto(ResultadoCompilacion Compilacion, ResultadoEjecucion? Ejecucion);

/// <summary>
/// Une el compilador (proyecto Core) con la base de datos: compila un esquema,
/// ejecuta su script en SQLite y guarda el resultado en el historial con sus tablas.
/// </summary>
public class ServicioCompilacion
{
    private readonly Compilador _compilador;
    private readonly EjecutorSqlite _ejecutor;
    private readonly CompiladorDbContext _contexto;

    public ServicioCompilacion(Compilador compilador, EjecutorSqlite ejecutor, CompiladorDbContext contexto)
    {
        _compilador = compilador;
        _ejecutor = ejecutor;
        _contexto = contexto;
    }

    /// <summary>Compila y, si no hay errores, ejecuta el script SQLite (fase 5). No guarda nada.</summary>
    public ResultadoCompleto Compilar(string codigo)
    {
        var resultado = _compilador.Compilar(codigo);
        var ejecucion = resultado.Exitosa ? _ejecutor.Ejecutar(resultado.Script(MotorBd.Sqlite)!.Contenido) : null;
        return new ResultadoCompleto(resultado, ejecucion);
    }

    /// <summary>Compila el esquema, registra la compilación y actualiza su estado.</summary>
    public async Task<(Compilacion Registro, ResultadoCompleto Resultado)> CompilarYRegistrarAsync(EsquemaBD esquema)
    {
        var completo = Compilar(esquema.CodigoFuente);
        var resultado = completo.Compilacion;
        var modelo = resultado.Modelo;
        var script = modelo is null ? null : resultado.Script(modelo.MotorPreferido);

        var registro = new Compilacion
        {
            EsquemaBDId = esquema.Id,
            EsquemaBD = esquema,
            Fecha = DateTime.Now,
            Exitosa = resultado.Exitosa,
            NombreBaseDatos = modelo?.Nombre ?? string.Empty,
            CantidadTokens = resultado.TokensSinFin.Count(),
            CantidadErrores = resultado.CantidadErrores,
            CantidadAdvertencias = resultado.CantidadAdvertencias,
            CantidadTablas = resultado.Ast?.Tablas.Count ?? 0,
            CantidadRelaciones = resultado.Relaciones.Count,
            CantidadRestricciones = modelo?.CantidadRestricciones ?? 0,
            CantidadIndices = modelo?.Indices.Count ?? 0,
            DuracionMs = Math.Round(resultado.DuracionTotalMs + (completo.Ejecucion?.DuracionMs ?? 0), 2),
            EjecucionValidada = completo.Ejecucion?.Exitosa,
            CodigoFuente = esquema.CodigoFuente,
            ScriptGenerado = script?.Contenido,
            MotorScript = script?.Titulo,
            Mensajes = resultado.Diagnosticos.Items.Count == 0
                ? null
                : string.Join("\n", resultado.Diagnosticos.Ordenados().Select(d => d.ToString()))
        };

        foreach (var tabla in modelo?.Tablas ?? new List<TablaModelo>())
        {
            registro.Tablas.Add(new TablaGenerada
            {
                Nombre = tabla.Nombre,
                Columnas = tabla.Columnas.Count,
                LlavePrimaria = string.Join(", ", tabla.LlavePrimaria.Select(c => c.Nombre)),
                LlavesForaneas = tabla.LlavesForaneas.Count,
                Restricciones = tabla.CantidadRestricciones,
                Referencias = tabla.LlavesForaneas.Count == 0
                    ? null
                    : string.Join(", ", tabla.LlavesForaneas.Select(f => $"{f.Columna.Nombre} → {f.TablaDestino.Nombre}.{f.ColumnaDestino.Nombre}"))
            });
        }

        esquema.Estado = !resultado.Exitosa
            ? EstadosEsquema.ConErrores
            : resultado.CantidadAdvertencias > 0 ? EstadosEsquema.ConAdvertencias : EstadosEsquema.Exitosa;
        esquema.UltimaCompilacion = registro.Fecha;

        _contexto.Compilaciones.Add(registro);
        await _contexto.SaveChangesAsync();
        return (registro, completo);
    }
}

using System.Text;
using CompiladorEsquemasBD.Core;
using CompiladorEsquemasBD.Core.Errores;
using CompiladorEsquemasBD.Core.Generacion;
using CompiladorEsquemasBD.Core.Modelo;

// ---------------------------------------------------------------------------
// esqc — compilador EsquemaDSL de línea de comandos
//
//   esqc <archivo.esq> [-o carpeta] [--tokens] [--ast] [--simbolos] [--todo] [--sql motor]
//   esqc --ejemplos              lista los ejemplos incrustados
//
// Código de salida: 0 = compilación exitosa, 1 = errores, 2 = uso incorrecto.
// ---------------------------------------------------------------------------

Console.OutputEncoding = Encoding.UTF8;

if (args.Length == 0 || args.Contains("-h") || args.Contains("--ayuda"))
{
    MostrarAyuda();
    return args.Length == 0 ? 2 : 0;
}

if (args.Contains("--ejemplos"))
{
    foreach (var ejemplo in EjemplosDsl.Todos) Console.WriteLine($"  {ejemplo.Nombre,-16} {ejemplo.Titulo}");
    return 0;
}

var archivo = args[0];
if (!File.Exists(archivo))
{
    Console.Error.WriteLine($"No se encontró el archivo '{archivo}'.");
    return 2;
}

var indiceSalida = Array.FindIndex(args, a => a is "-o" or "--salida");
var carpetaSalida = indiceSalida >= 0 && indiceSalida + 1 < args.Length ? args[indiceSalida + 1] : null;
var todo = args.Contains("--todo");

var resultado = new Compilador().Compilar(File.ReadAllText(archivo));

Titulo($"EsquemaDSL → scripts SQL  |  {Path.GetFileName(archivo)}");

if (todo || args.Contains("--tokens"))
{
    Titulo("1. Tokens (análisis léxico)");
    Console.WriteLine($"{"#",4}  {"Token",-14} {"Lexema",-24} {"Línea:Col",-9}  Categoría");
    var i = 1;
    foreach (var t in resultado.TokensSinFin)
        Console.WriteLine($"{i++,4}  {t.NombreToken,-14} {Recortar(t.Lexema, 24),-24} {$"{t.Linea}:{t.Columna}",-9}  {t.Categoria}");
}

if ((todo || args.Contains("--ast")) && resultado.Ast is not null)
{
    Titulo("2. Árbol de sintaxis abstracta (AST)");
    Console.Write(resultado.AstTexto);
}

if ((todo || args.Contains("--simbolos")) && resultado.TablaSimbolos is not null)
{
    Titulo("3. Tabla de símbolos");
    Console.Write(resultado.TablaSimbolos.Imprimir());
}

Titulo("Fases del compilador");
foreach (var fase in resultado.Fases)
{
    var marca = fase.Estado switch
    {
        EstadoFase.Exitosa => "[OK]  ",
        EstadoFase.ConAdvertencias => "[ADV] ",
        EstadoFase.ConErrores => "[ERR] ",
        _ => "[--]  "
    };
    Console.WriteLine($"{marca}{fase.Nombre,-28} {fase.DuracionMs,7:0.00} ms  {fase.Detalle}");
}

if (resultado.Diagnosticos.Items.Count > 0)
{
    Titulo("Diagnósticos");
    foreach (var d in resultado.Diagnosticos.Ordenados())
    {
        Console.ForegroundColor = d.Severidad switch
        {
            Severidad.Error => ConsoleColor.Red,
            Severidad.Advertencia => ConsoleColor.Yellow,
            _ => ConsoleColor.Gray
        };
        Console.WriteLine(d.ToString());
        Console.ResetColor();
    }
}

if (resultado.Exitosa)
{
    var modelo = resultado.Modelo!;
    Titulo("Tablas y relaciones");
    Console.WriteLine($"  Orden de creación: {string.Join(" → ", modelo.OrdenCreacion.Select(t => t.Nombre))}");
    foreach (var t in modelo.Tablas)
        Console.WriteLine($"  {t.Nombre,-16} {t.Columnas.Count,2} columnas  PK({string.Join(", ", t.LlavePrimaria.Select(c => c.Nombre))})");
    foreach (var fk in modelo.LlavesForaneas)
        Console.WriteLine($"  {fk.Cardinalidad}  {fk.TablaDestino.Nombre}.{fk.ColumnaDestino.Nombre} → {fk.Tabla.Nombre}.{fk.Columna.Nombre}");

    var indiceSql = Array.FindIndex(args, a => a == "--sql");
    if (indiceSql >= 0 && indiceSql + 1 < args.Length)
    {
        var motor = args[indiceSql + 1].ToLowerInvariant() switch
        {
            "mysql" => MotorBd.MySql,
            "postgresql" or "postgres" => MotorBd.PostgreSql,
            "sqlite" => MotorBd.Sqlite,
            _ => MotorBd.SqlServer
        };
        Titulo($"Script {GeneradorCodigo.Para(motor).NombreMotor}");
        Console.Write(resultado.Script(motor)!.Contenido);
    }

    if (carpetaSalida is not null)
    {
        var destino = Path.Combine(carpetaSalida, resultado.NombreProyecto);
        if (Directory.Exists(destino)) Directory.Delete(destino, recursive: true);
        GeneradorCodigo.Escribir(resultado.Archivos, destino);
        Console.WriteLine();
        Console.WriteLine($"Se escribieron {resultado.Archivos.Count} archivos en {Path.GetFullPath(destino)}");
        foreach (var a in resultado.Archivos) Console.WriteLine($"  {a.Ruta}");
    }
}

Console.WriteLine();
Console.ForegroundColor = resultado.Exitosa ? ConsoleColor.Green : ConsoleColor.Red;
Console.WriteLine(resultado.Exitosa
    ? $"COMPILACIÓN EXITOSA en {resultado.DuracionTotalMs:0.0} ms ({N(resultado.CantidadAdvertencias, "advertencia", "advertencias")})."
    : $"COMPILACIÓN FALLIDA: {N(resultado.CantidadErrores, "error", "errores")}, {N(resultado.CantidadAdvertencias, "advertencia", "advertencias")}.");
Console.ResetColor();
return resultado.Exitosa ? 0 : 1;

static void Titulo(string texto)
{
    Console.WriteLine();
    Console.WriteLine(texto);
    Console.WriteLine(new string('=', Math.Min(texto.Length, 78)));
}

static string N(int cantidad, string singular, string plural) => $"{cantidad} {(cantidad == 1 ? singular : plural)}";

static string Recortar(string texto, int maximo) =>
    texto.Replace("\n", "\\n").Length <= maximo ? texto.Replace("\n", "\\n") : texto.Replace("\n", "\\n")[..(maximo - 1)] + "…";

static void MostrarAyuda()
{
    Console.WriteLine("""
        esqc — Compilador EsquemaDSL → scripts SQL (SQL Server, MySQL, PostgreSQL, SQLite)

        Uso:
          esqc <archivo.esq> [opciones]
          esqc --ejemplos

        Opciones:
          -o, --salida <carpeta>  Escribe los scripts, el diagrama ER y el diccionario de datos
          --sql <motor>           Muestra el script de sqlserver | mysql | postgresql | sqlite
          --tokens                Muestra la tabla de tokens (fase léxica)
          --ast                   Muestra el árbol de sintaxis abstracta
          --simbolos              Muestra la tabla de símbolos
          --todo                  Muestra tokens, AST y tabla de símbolos

        Ejemplo:
          dotnet run --project src/CompiladorEsquemasBD.Cli -- ejemplos/validos/02_biblioteca.esq --todo --sql mysql -o salida
        """);
}

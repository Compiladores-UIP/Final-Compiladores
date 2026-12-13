using System.IO.Compression;
using System.Text;
using CompiladorEsquemasBD.Core.Modelo;

namespace CompiladorEsquemasBD.Core.Generacion;

/// <summary>
/// FASE 4 — Generación de código.
/// Recorre la representación intermedia (ModeloEsquema) y produce un script
/// por motor (SQL Server, MySQL, PostgreSQL y SQLite), el diagrama
/// entidad-relación, el diccionario de datos y un README.
/// </summary>
public static class GeneradorCodigo
{
    public static IReadOnlyList<GeneradorSql> Generadores { get; } = new GeneradorSql[]
    {
        new GeneradorSqlServer(), new GeneradorMySql(), new GeneradorPostgreSql(), new GeneradorSqlite()
    };

    public static GeneradorSql Para(MotorBd motor) => Generadores.First(g => g.Motor == motor);

    public static IReadOnlyList<ArchivoGenerado> Generar(ModeloEsquema modelo)
    {
        // El motor preferido del programa va primero.
        var archivos = Generadores.OrderBy(g => g.Motor == modelo.MotorPreferido ? 0 : 1)
            .Select(g => g.Generar(modelo)).ToList();
        archivos.Add(GeneradorDocumentacion.DiagramaEr(modelo));
        archivos.Add(GeneradorDocumentacion.Diccionario(modelo, Para(modelo.MotorPreferido)));
        archivos.Add(GeneradorDocumentacion.Readme(modelo));
        return archivos;
    }

    /// <summary>Escribe los archivos en disco bajo la carpeta indicada.</summary>
    public static void Escribir(IEnumerable<ArchivoGenerado> archivos, string carpeta)
    {
        foreach (var archivo in archivos)
        {
            var ruta = Path.Combine(carpeta, archivo.Ruta.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
            File.WriteAllText(ruta, archivo.Contenido, new UTF8Encoding(false));
        }
    }

    /// <summary>Empaqueta los archivos en un .zip con una carpeta raíz.</summary>
    public static byte[] CrearZip(IEnumerable<ArchivoGenerado> archivos, string carpetaRaiz)
    {
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var archivo in archivos)
            {
                var entrada = zip.CreateEntry($"{carpetaRaiz}/{archivo.Ruta}", CompressionLevel.Optimal);
                using var escritor = new StreamWriter(entrada.Open(), new UTF8Encoding(false));
                escritor.Write(archivo.Contenido);
            }
        }

        return memoria.ToArray();
    }
}

using System.Text.RegularExpressions;
using CompiladorEsquemasBD.Core;
using CompiladorEsquemasBD.Core.Modelo;
using Microsoft.Data.Sqlite;
using static CompiladorEsquemasBD.Tests.Utilidades;

namespace CompiladorEsquemasBD.Tests;

/// <summary>
/// Pruebas de extremo a extremo con los archivos de la carpeta ejemplos/:
///  - cada ejemplo válido compila sin errores y su script SQLite se ejecuta;
///  - cada ejemplo inválido produce, al menos, los códigos de la línea "// ESPERADO: ...".
/// </summary>
public class EjemplosTests
{
    public static IEnumerable<object[]> EjemplosValidos() =>
        Directory.GetFiles(Path.Combine(RaizRepositorio(), "ejemplos", "validos"), "*.esq")
            .OrderBy(f => f).Select(f => new object[] { Path.GetFileName(f) });

    public static IEnumerable<object[]> EjemplosInvalidos() =>
        Directory.GetFiles(Path.Combine(RaizRepositorio(), "ejemplos", "invalidos"), "*.esq")
            .OrderBy(f => f).Select(f => new object[] { Path.GetFileName(f) });

    [Theory]
    [MemberData(nameof(EjemplosValidos))]
    public void LosEjemplosValidosCompilanYSeEjecutanEnSqlite(string archivo)
    {
        var fuente = File.ReadAllText(Path.Combine(RaizRepositorio(), "ejemplos", "validos", archivo));
        var resultado = Compilar(fuente);

        Assert.True(resultado.Exitosa, string.Join("\n", resultado.Diagnosticos));
        Assert.Equal(7, resultado.Archivos.Count);

        using var conexion = new SqliteConnection("Data Source=:memory:");
        conexion.Open();
        using var comando = conexion.CreateCommand();
        comando.CommandText = resultado.Script(MotorBd.Sqlite)!.Contenido;
        comando.ExecuteNonQuery();
        comando.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'";
        Assert.Equal((long)resultado.Modelo!.Tablas.Count, (long)comando.ExecuteScalar()!);
    }

    [Theory]
    [MemberData(nameof(EjemplosInvalidos))]
    public void LosEjemplosInvalidosReportanLosErroresEsperados(string archivo)
    {
        var fuente = File.ReadAllText(Path.Combine(RaizRepositorio(), "ejemplos", "invalidos", archivo));
        var esperados = Regex.Match(fuente, @"ESPERADO:\s*(.+)").Groups[1].Value
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        var resultado = Compilar(fuente);

        Assert.False(resultado.Exitosa);
        Assert.NotEmpty(esperados);
        foreach (var codigo in esperados)
            Assert.Contains(codigo, CodigosDeError(resultado));
    }

    [Fact]
    public void LosEjemplosEstanIncrustadosEnElEnsamblado()
    {
        Assert.Equal(EjemplosValidos().Count(), EjemplosDsl.Todos.Count);
        Assert.All(EjemplosDsl.Todos, e => Assert.False(string.IsNullOrWhiteSpace(e.Codigo)));
    }

    [Fact]
    public void TodosLosDiagnosticosTienenPosicionValida()
    {
        foreach (var archivo in Directory.GetFiles(Path.Combine(RaizRepositorio(), "ejemplos", "invalidos"), "*.esq"))
        {
            var fuente = File.ReadAllText(archivo);
            var lineas = fuente.Split('\n').Length;
            Assert.All(Compilar(fuente).Diagnosticos, d =>
            {
                Assert.InRange(d.Linea, 1, lineas);
                Assert.True(d.Columna >= 1);
            });
        }
    }
}

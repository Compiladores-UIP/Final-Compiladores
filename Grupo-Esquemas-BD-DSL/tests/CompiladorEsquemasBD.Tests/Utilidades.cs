using CompiladorEsquemasBD.Core;
using CompiladorEsquemasBD.Core.Errores;

namespace CompiladorEsquemasBD.Tests;

/// <summary>Ayudas comunes para las pruebas.</summary>
internal static class Utilidades
{
    public static ResultadoCompilacion Compilar(string fuente) => new Compilador().Compilar(fuente);

    public static List<string> CodigosDeError(ResultadoCompilacion r) =>
        r.Diagnosticos.Where(d => d.Severidad == Severidad.Error).Select(d => d.Codigo).ToList();

    public static List<string> CodigosDeAdvertencia(ResultadoCompilacion r) =>
        r.Diagnosticos.Where(d => d.Severidad == Severidad.Advertencia).Select(d => d.Codigo).ToList();

    /// <summary>Busca la carpeta raíz del repositorio (la que contiene "ejemplos").</summary>
    public static string RaizRepositorio()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "ejemplos")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("No se encontró la carpeta 'ejemplos'.");
    }

    /// <summary>Programa válido mínimo usado como base en varias pruebas.</summary>
    public const string ProgramaBase = """
        BASEDATOS Tienda {
            DESCRIPCION "Tienda de prueba"
            MOTOR SQLSERVER
        }
        TABLA Categoria {
            Id: ENTERO PK AUTOINCREMENTO
            Nombre: TEXTO(60) NO_NULO UNICO
        }
        TABLA Producto {
            Id: ENTERO PK AUTOINCREMENTO
            Nombre: TEXTO(100) NO_NULO
            Precio: DECIMAL(10, 2) NO_NULO DEFECTO 0 VERIFICAR(>= 0)
            Activo: BOOLEANO DEFECTO VERDADERO
            CategoriaId: ENTERO NO_NULO FK(Categoria) EN_BORRAR CASCADA
        }
        INDICE IX_Producto_Nombre EN Producto(Nombre)
        """;
}

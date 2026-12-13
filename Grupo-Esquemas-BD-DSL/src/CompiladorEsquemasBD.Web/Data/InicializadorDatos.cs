using CompiladorEsquemasBD.Core;
using CompiladorEsquemasBD.Web.Models;
using CompiladorEsquemasBD.Web.Services;

namespace CompiladorEsquemasBD.Web.Data;

/// <summary>Crea la base de datos y carga esquemas de ejemplo la primera vez que se ejecuta la aplicación.</summary>
public static class InicializadorDatos
{
    private const string AutorEjemplos = "Ana Vallarino y Joshimar Osorio";

    private static readonly Dictionary<string, string> NombresEjemplos = new()
    {
        ["01_infografia"] = "Usuarios y roles (infografía)",
        ["02_biblioteca"] = "Biblioteca",
        ["03_universidad"] = "Universidad",
        ["04_empresa"] = "Empresa"
    };

    /// <summary>Programa con errores intencionales para demostrar el manejo de errores.</summary>
    private const string ProgramaConErrores = """
        // Ejemplo con errores semánticos intencionales
        BASEDATOS Inventario

        TABLA Bodega {
            Id: ENTERO PK AUTOINCREMENTO
            Nombre: VARCHAR(80) NO_NULO
        }

        TABLA Articulo {
            Id: ENTERO PK AUTOINCREMENTO
            Stock: ENTERO DEFECTO "cero"
            Precio: DECIMAL(10, 2) VERIFICAR(ENTRE 100 Y 1)
            BodegaId: ENTERO FK(Bodegas)
        }
        """;

    public static async Task InicializarAsync(IServiceProvider servicios)
    {
        using var alcance = servicios.CreateScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<CompiladorDbContext>();
        var servicio = alcance.ServiceProvider.GetRequiredService<ServicioCompilacion>();

        contexto.Database.EnsureCreated();
        if (contexto.Esquemas.Any()) return;

        var ahora = DateTime.Now;
        var esquemas = EjemplosDsl.Todos.Select(e => new EsquemaBD
        {
            Nombre = NombresEjemplos.GetValueOrDefault(e.Nombre, e.Nombre),
            Descripcion = e.Titulo,
            Autor = AutorEjemplos,
            CodigoFuente = e.Codigo,
            FechaCreacion = ahora,
            FechaModificacion = ahora
        }).ToList();

        esquemas.Add(new EsquemaBD
        {
            Nombre = "Inventario (con errores)",
            Descripcion = "Ejemplo con errores semánticos para demostrar la detección y el reporte de errores.",
            Autor = AutorEjemplos,
            CodigoFuente = ProgramaConErrores,
            FechaCreacion = ahora,
            FechaModificacion = ahora
        });

        foreach (var esquema in esquemas) contexto.Esquemas.Add(esquema);
        await contexto.SaveChangesAsync();

        foreach (var esquema in esquemas) await servicio.CompilarYRegistrarAsync(esquema);
    }
}

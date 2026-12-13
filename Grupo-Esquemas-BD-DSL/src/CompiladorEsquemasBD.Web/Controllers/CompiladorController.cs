using CompiladorEsquemasBD.Core;
using CompiladorEsquemasBD.Core.Generacion;
using CompiladorEsquemasBD.Web.Data;
using CompiladorEsquemasBD.Web.Models;
using CompiladorEsquemasBD.Web.Services;
using CompiladorEsquemasBD.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompiladorEsquemasBD.Web.Controllers;

/// <summary>Editor libre: escribir EsquemaDSL, compilar, ver las fases y descargar los scripts generados.</summary>
public class CompiladorController : Controller
{
    private const string EjemploInicial = "02_biblioteca";

    private readonly ServicioCompilacion _servicio;
    private readonly CompiladorDbContext _contexto;

    public CompiladorController(ServicioCompilacion servicio, CompiladorDbContext contexto)
    {
        _servicio = servicio;
        _contexto = contexto;
    }

    [HttpGet]
    public IActionResult Index(string? ejemplo)
    {
        var seleccionado = EjemplosDsl.Buscar(ejemplo ?? EjemploInicial) ?? EjemplosDsl.Todos.FirstOrDefault();
        return View(new EditorViewModel
        {
            Codigo = seleccionado?.Codigo ?? string.Empty,
            Ejemplo = seleccionado?.Nombre,
            Ejemplos = EjemplosDsl.Todos
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Index(EditorViewModel modelo)
    {
        modelo.Resultado = _servicio.Compilar(modelo.Codigo ?? string.Empty);
        modelo.Ejemplos = EjemplosDsl.Todos;
        return View(modelo);
    }

    /// <summary>Compila y devuelve los scripts SQL, el diagrama y el diccionario en un .zip.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Descargar(string codigo)
    {
        var resultado = _servicio.Compilar(codigo ?? string.Empty).Compilacion;
        if (!resultado.Exitosa)
        {
            TempData["Error"] = "El código tiene errores: corríjalos antes de descargar los scripts.";
            return RedirectToAction(nameof(Index));
        }

        var zip = GeneradorCodigo.CrearZip(resultado.Archivos, resultado.NombreProyecto);
        return File(zip, "application/zip", $"{resultado.NombreProyecto}.zip");
    }

    /// <summary>Guarda el código del editor como un nuevo esquema (CRUD) y lo compila.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(EditorViewModel modelo)
    {
        var codigo = modelo.Codigo ?? string.Empty;
        var nombre = string.IsNullOrWhiteSpace(modelo.NombreGuardar)
            ? _servicio.Compilar(codigo).Compilacion.Modelo?.Nombre ?? $"Esquema {DateTime.Now:yyyy-MM-dd HH:mm}"
            : modelo.NombreGuardar.Trim();

        var base_ = nombre.Length > 95 ? nombre[..95] : nombre;
        var n = 2;
        while (await _contexto.Esquemas.AnyAsync(d => d.Nombre == nombre)) nombre = $"{base_} ({n++})";

        var esquema = new EsquemaBD
        {
            Nombre = nombre,
            Descripcion = "Creada desde el editor del compilador.",
            CodigoFuente = codigo,
            FechaCreacion = DateTime.Now,
            FechaModificacion = DateTime.Now
        };
        _contexto.Esquemas.Add(esquema);
        await _contexto.SaveChangesAsync();
        await _servicio.CompilarYRegistrarAsync(esquema);

        TempData["Mensaje"] = $"Se guardó el esquema '{esquema.Nombre}'.";
        return RedirectToAction("Detalle", "Esquemas", new { id = esquema.Id });
    }
}

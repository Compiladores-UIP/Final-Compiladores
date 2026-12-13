using CompiladorEsquemasBD.Core.Generacion;
using CompiladorEsquemasBD.Web.Data;
using CompiladorEsquemasBD.Web.Services;
using CompiladorEsquemasBD.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompiladorEsquemasBD.Web.Controllers;

/// <summary>Historial de compilaciones: consultar, ver el detalle de cada fase, descargar y eliminar.</summary>
public class CompilacionesController : Controller
{
    private readonly CompiladorDbContext _contexto;
    private readonly ServicioCompilacion _servicio;

    public CompilacionesController(CompiladorDbContext contexto, ServicioCompilacion servicio)
    {
        _contexto = contexto;
        _servicio = servicio;
    }

    public async Task<IActionResult> Index(string? resultado)
    {
        var consulta = _contexto.Compilaciones.Include(c => c.EsquemaBD).AsNoTracking().AsQueryable();
        if (resultado == "exitosas") consulta = consulta.Where(c => c.Exitosa);
        if (resultado == "fallidas") consulta = consulta.Where(c => !c.Exitosa);

        ViewData["Resultado"] = resultado;
        return View(await consulta.OrderByDescending(c => c.Id).ToListAsync());
    }

    /// <summary>
    /// Muestra una compilación guardada. Se recompila la copia del código para
    /// reconstruir tokens, AST, tabla de símbolos y ejecución (el compilador es determinista).
    /// </summary>
    public async Task<IActionResult> Detalle(int id)
    {
        var compilacion = await _contexto.Compilaciones
            .Include(c => c.EsquemaBD)
            .Include(c => c.Tablas)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
        if (compilacion is null) return NotFound();

        return View(new DetalleCompilacionViewModel
        {
            Compilacion = compilacion,
            Resultado = _servicio.Compilar(compilacion.CodigoFuente)
        });
    }

    public async Task<IActionResult> Descargar(int id)
    {
        var compilacion = await _contexto.Compilaciones.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (compilacion is null) return NotFound();

        var resultado = _servicio.Compilar(compilacion.CodigoFuente).Compilacion;
        if (!resultado.Exitosa) return BadRequest("Esta compilación tuvo errores y no generó scripts.");

        return File(GeneradorCodigo.CrearZip(resultado.Archivos, resultado.NombreProyecto), "application/zip",
            $"{resultado.NombreProyecto}.zip");
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id)
    {
        var compilacion = await _contexto.Compilaciones.Include(c => c.EsquemaBD).AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
        return compilacion is null ? NotFound() : View(compilacion);
    }

    [HttpPost, ActionName("Eliminar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarConfirmado(int id)
    {
        var compilacion = await _contexto.Compilaciones.FindAsync(id);
        if (compilacion is not null)
        {
            _contexto.Compilaciones.Remove(compilacion);
            await _contexto.SaveChangesAsync();
            TempData["Mensaje"] = $"Se eliminó la compilación #{id} del historial.";
        }

        return RedirectToAction(nameof(Index));
    }
}

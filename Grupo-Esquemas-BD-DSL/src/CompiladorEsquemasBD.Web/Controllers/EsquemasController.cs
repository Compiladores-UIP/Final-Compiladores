using CompiladorEsquemasBD.Core;
using CompiladorEsquemasBD.Core.Generacion;
using CompiladorEsquemasBD.Web.Data;
using CompiladorEsquemasBD.Web.Models;
using CompiladorEsquemasBD.Web.Services;
using CompiladorEsquemasBD.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompiladorEsquemasBD.Web.Controllers;

/// <summary>
/// CRUD de esquemas de base de datos (Crear, Leer, Actualizar, Eliminar) y acción
/// Compilar, que ejecuta todas las fases, prueba el script y guarda el resultado en el historial.
/// </summary>
public class EsquemasController : Controller
{
    private readonly CompiladorDbContext _contexto;
    private readonly ServicioCompilacion _servicio;

    public EsquemasController(CompiladorDbContext contexto, ServicioCompilacion servicio)
    {
        _contexto = contexto;
        _servicio = servicio;
    }

    // ------------------------------------------------------------------
    // LEER: listado con búsqueda y filtro por estado
    // ------------------------------------------------------------------
    public async Task<IActionResult> Index(string? buscar, string? estado)
    {
        var consulta = _contexto.Esquemas.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(buscar))
            consulta = consulta.Where(d => EF.Functions.Like(d.Nombre, $"%{buscar}%")
                                        || (d.Descripcion != null && EF.Functions.Like(d.Descripcion, $"%{buscar}%")));
        if (!string.IsNullOrWhiteSpace(estado))
            consulta = consulta.Where(d => d.Estado == estado);

        ViewData["Buscar"] = buscar;
        ViewData["Estado"] = estado;
        ViewData["Conteos"] = await _contexto.Compilaciones
            .GroupBy(c => c.EsquemaBDId)
            .Select(g => new { g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Cantidad);
        return View(await consulta.OrderBy(d => d.Nombre).ToListAsync());
    }

    // ------------------------------------------------------------------
    // LEER: detalle con historial de compilaciones
    // ------------------------------------------------------------------
    public async Task<IActionResult> Detalle(int id)
    {
        var esquema = await _contexto.Esquemas.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (esquema is null) return NotFound();

        var compilaciones = await _contexto.Compilaciones.AsNoTracking()
            .Where(c => c.EsquemaBDId == id)
            .OrderByDescending(c => c.Id)
            .ToListAsync();

        return View(new DetalleEsquemaViewModel { Esquema = esquema, Compilaciones = compilaciones });
    }

    // ------------------------------------------------------------------
    // CREAR
    // ------------------------------------------------------------------
    [HttpGet]
    public IActionResult Crear() => View(new EsquemaBD
    {
        CodigoFuente = EjemplosDsl.Buscar("01_infografia")?.Codigo ?? string.Empty
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear([Bind("Nombre,Descripcion,Autor,CodigoFuente")] EsquemaBD esquema, string? accion)
    {
        await ValidarNombreUnicoAsync(esquema);
        if (!ModelState.IsValid) return View(esquema);

        esquema.FechaCreacion = DateTime.Now;
        esquema.FechaModificacion = esquema.FechaCreacion;
        esquema.Estado = EstadosEsquema.SinCompilar;
        _contexto.Esquemas.Add(esquema);
        await _contexto.SaveChangesAsync();

        if (accion == "compilar") return await CompilarYMostrarAsync(esquema);

        TempData["Mensaje"] = $"Se creó el esquema '{esquema.Nombre}'.";
        return RedirectToAction(nameof(Detalle), new { id = esquema.Id });
    }

    // ------------------------------------------------------------------
    // ACTUALIZAR
    // ------------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var esquema = await _contexto.Esquemas.FindAsync(id);
        return esquema is null ? NotFound() : View(esquema);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(int id, [Bind("Id,Nombre,Descripcion,Autor,CodigoFuente")] EsquemaBD datos, string? accion)
    {
        if (id != datos.Id) return BadRequest();

        var esquema = await _contexto.Esquemas.FindAsync(id);
        if (esquema is null) return NotFound();

        await ValidarNombreUnicoAsync(datos);
        if (!ModelState.IsValid) return View(datos);

        var cambioCodigo = esquema.CodigoFuente != datos.CodigoFuente;
        esquema.Nombre = datos.Nombre;
        esquema.Descripcion = datos.Descripcion;
        esquema.Autor = datos.Autor;
        esquema.CodigoFuente = datos.CodigoFuente;
        esquema.FechaModificacion = DateTime.Now;
        if (cambioCodigo) esquema.Estado = EstadosEsquema.SinCompilar;
        await _contexto.SaveChangesAsync();

        if (accion == "compilar") return await CompilarYMostrarAsync(esquema);

        TempData["Mensaje"] = $"Se actualizó el esquema '{esquema.Nombre}'.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    // ------------------------------------------------------------------
    // ELIMINAR (con confirmación; borra en cascada su historial)
    // ------------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Eliminar(int id)
    {
        var esquema = await _contexto.Esquemas.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (esquema is null) return NotFound();

        ViewData["Compilaciones"] = await _contexto.Compilaciones.CountAsync(c => c.EsquemaBDId == id);
        return View(esquema);
    }

    [HttpPost, ActionName("Eliminar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarConfirmado(int id)
    {
        var esquema = await _contexto.Esquemas.FindAsync(id);
        if (esquema is not null)
        {
            _contexto.Esquemas.Remove(esquema);
            await _contexto.SaveChangesAsync();
            TempData["Mensaje"] = $"Se eliminó el esquema '{esquema.Nombre}' y su historial.";
        }

        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------
    // COMPILAR y DESCARGAR
    // ------------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Compilar(int id)
    {
        var esquema = await _contexto.Esquemas.FindAsync(id);
        return esquema is null ? NotFound() : await CompilarYMostrarAsync(esquema);
    }

    public async Task<IActionResult> Descargar(int id)
    {
        var esquema = await _contexto.Esquemas.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (esquema is null) return NotFound();

        var resultado = _servicio.Compilar(esquema.CodigoFuente).Compilacion;
        if (!resultado.Exitosa)
        {
            TempData["Error"] = "El esquema tiene errores de compilación; no se pueden generar los scripts.";
            return RedirectToAction(nameof(Detalle), new { id });
        }

        return File(GeneradorCodigo.CrearZip(resultado.Archivos, resultado.NombreProyecto), "application/zip",
            $"{resultado.NombreProyecto}.zip");
    }

    private async Task<IActionResult> CompilarYMostrarAsync(EsquemaBD esquema)
    {
        var (registro, completo) = await _servicio.CompilarYRegistrarAsync(esquema);
        var resultado = completo.Compilacion;
        TempData[resultado.Exitosa ? "Mensaje" : "Error"] = resultado.Exitosa
            ? $"Compilación exitosa de '{esquema.Nombre}': {Plural(resultado.Modelo!.Tablas.Count, "tabla", "tablas")}, {Plural(resultado.Relaciones.Count, "relación", "relaciones")} y 4 scripts SQL."
            : $"La compilación de '{esquema.Nombre}' terminó con {Plural(resultado.CantidadErrores, "error", "errores")}.";
        return RedirectToAction("Detalle", "Compilaciones", new { id = registro.Id });
    }

    private async Task ValidarNombreUnicoAsync(EsquemaBD esquema)
    {
        if (string.IsNullOrWhiteSpace(esquema.Nombre)) return;
        var existe = await _contexto.Esquemas.AnyAsync(d => d.Nombre == esquema.Nombre && d.Id != esquema.Id);
        if (existe) ModelState.AddModelError(nameof(EsquemaBD.Nombre), "Ya existe un esquema con ese nombre.");
    }

    private static string Plural(int cantidad, string singular, string plural) =>
        $"{cantidad} {(cantidad == 1 ? singular : plural)}";
}

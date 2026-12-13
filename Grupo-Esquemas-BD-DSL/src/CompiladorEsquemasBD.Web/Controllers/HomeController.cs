using System.Diagnostics;
using CompiladorEsquemasBD.Web.Data;
using CompiladorEsquemasBD.Web.Models;
using CompiladorEsquemasBD.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompiladorEsquemasBD.Web.Controllers;

public class HomeController : Controller
{
    private readonly CompiladorDbContext _contexto;

    public HomeController(CompiladorDbContext contexto) => _contexto = contexto;

    /// <summary>Panel principal con métricas del CRUD y las últimas compilaciones.</summary>
    public async Task<IActionResult> Index()
    {
        var modelo = new InicioViewModel
        {
            TotalEsquemas = await _contexto.Esquemas.CountAsync(),
            TotalCompilaciones = await _contexto.Compilaciones.CountAsync(),
            CompilacionesExitosas = await _contexto.Compilaciones.CountAsync(c => c.Exitosa),
            TotalTablas = await _contexto.TablasGeneradas.CountAsync(),
            UltimasCompilaciones = await _contexto.Compilaciones
                .Include(c => c.EsquemaBD)
                .OrderByDescending(c => c.Id)
                .Take(6)
                .AsNoTracking()
                .ToListAsync()
        };
        return View(modelo);
    }

    /// <summary>Referencia del lenguaje: gramática, tokens, tipos, restricciones y errores.</summary>
    public IActionResult Lenguaje() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}

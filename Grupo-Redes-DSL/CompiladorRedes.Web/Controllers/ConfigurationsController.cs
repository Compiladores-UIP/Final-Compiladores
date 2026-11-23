using CompiladorRedes.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompiladorRedes.Web.Controllers;

public class ConfigurationsController : AppController
{
    public ConfigurationsController(AppDbContext db, ILogger<ConfigurationsController> log) : base(db, log) { }

    public async Task<IActionResult> Index() =>
        View(await Db.GeneratedConfigurations.Include(c => c.Errors).AsNoTracking()
            .OrderByDescending(c => c.CreatedAt).Take(100).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var model = await Db.GeneratedConfigurations.Include(c => c.Errors).AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var model = await Db.GeneratedConfigurations.FindAsync(id);
        if (model is null) return NotFound();

        Db.GeneratedConfigurations.Remove(model); // sus errores se eliminan en cascada
        Audit("Eliminar", "Configuración", id, $"Dispositivos={model.DeviceNames}");
        if (await TrySaveAsync()) TempData["Ok"] = "Registro eliminado del historial.";
        return RedirectToAction(nameof(Index));
    }
}

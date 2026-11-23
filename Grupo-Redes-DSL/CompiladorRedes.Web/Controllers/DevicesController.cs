using CompiladorRedes.Core;
using CompiladorRedes.Web.Data;
using CompiladorRedes.Web.Models;
using CompiladorRedes.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CompiladorRedes.Web.Controllers;

public class DevicesController : AppController
{
    public DevicesController(AppDbContext db, ILogger<DevicesController> log) : base(db, log) { }

    public async Task<IActionResult> Index() =>
        View(await Db.Devices.Include(d => d.NetworkProfile).Include(d => d.Interfaces).Include(d => d.Routes)
            .AsNoTracking().OrderBy(d => d.NetworkProfile!.Name).ThenBy(d => d.Name).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var device = await Db.Devices.Include(d => d.NetworkProfile).Include(d => d.Interfaces).Include(d => d.Routes)
            .AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        return device is null ? NotFound() : View(device);
    }

    public async Task<IActionResult> Create()
    {
        if (!await Db.NetworkProfiles.AnyAsync())
        {
            TempData["Error"] = "Primero crea un perfil de red.";
            return RedirectToAction("Create", "Profiles");
        }
        await LoadProfilesAsync(null);
        return View(new Device());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,NetworkProfileId")] Device model)
    {
        await ValidateAsync(model);
        if (!ModelState.IsValid) { await LoadProfilesAsync(model.NetworkProfileId); return View(model); }

        Db.Devices.Add(model);
        Audit("Crear", "Dispositivo", null, $"Nombre={model.Name}");
        if (!await TrySaveAsync()) { await LoadProfilesAsync(model.NetworkProfileId); return View(model); }

        TempData["Ok"] = "Dispositivo creado. Ahora agrega sus interfaces y rutas.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await Db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (model is null) return NotFound();
        await LoadProfilesAsync(model.NetworkProfileId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,NetworkProfileId")] Device model)
    {
        if (id != model.Id) return BadRequest();
        var entity = await Db.Devices.FindAsync(id);
        if (entity is null) return NotFound();

        await ValidateAsync(model);
        if (!ModelState.IsValid) { await LoadProfilesAsync(model.NetworkProfileId); return View(model); }

        entity.Name = model.Name;
        entity.NetworkProfileId = model.NetworkProfileId;
        Audit("Editar", "Dispositivo", id, $"Nombre={model.Name}");
        if (!await TrySaveAsync()) { await LoadProfilesAsync(model.NetworkProfileId); return View(model); }

        TempData["Ok"] = "Dispositivo actualizado.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var device = await Db.Devices.FindAsync(id);
        if (device is null) return NotFound();

        Db.Devices.Remove(device); // sus interfaces y rutas se eliminan en cascada
        Audit("Eliminar", "Dispositivo", id, $"Nombre={device.Name}");
        if (await TrySaveAsync()) TempData["Ok"] = "Dispositivo eliminado junto con sus interfaces y rutas.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Convierte el dispositivo del inventario a DSL, lo pasa por el compilador completo y guarda el resultado.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(int id)
    {
        var device = await Db.Devices.Include(d => d.Interfaces).Include(d => d.Routes).FirstOrDefaultAsync(d => d.Id == id);
        if (device is null) return NotFound();

        string source = DslBuilder.FromDevice(device);
        var result = NetworkCompiler.Compile(source);
        var record = ConfigurationFactory.Create(result, source, device.Id, User.Identity?.Name ?? "anónimo");
        Db.GeneratedConfigurations.Add(record);
        Audit("Generar", "Dispositivo", id, result.Success ? "Configuración generada" : "Compilación con errores");

        if (!await TrySaveAsync()) return RedirectToAction(nameof(Details), new { id });
        return RedirectToAction("Details", "Configurations", new { id = record.Id });
    }

    private async Task ValidateAsync(Device model)
    {
        if (!await Db.NetworkProfiles.AnyAsync(p => p.Id == model.NetworkProfileId))
            ModelState.AddModelError(nameof(model.NetworkProfileId), "Elige un perfil válido");
        if (await Db.Devices.AnyAsync(d => d.NetworkProfileId == model.NetworkProfileId && d.Name == model.Name && d.Id != model.Id))
            ModelState.AddModelError(nameof(model.Name), "Ya existe un dispositivo con ese nombre en el perfil");
    }

    private async Task LoadProfilesAsync(int? selected) =>
        ViewBag.Profiles = new SelectList(await Db.NetworkProfiles.AsNoTracking().OrderBy(p => p.Name).ToListAsync(),
            "Id", "Name", selected);
}

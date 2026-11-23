using CompiladorRedes.Web.Data;
using CompiladorRedes.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompiladorRedes.Web.Controllers;

public class ProfilesController : AppController
{
    public ProfilesController(AppDbContext db, ILogger<ProfilesController> log) : base(db, log) { }

    public async Task<IActionResult> Index() =>
        View(await Db.NetworkProfiles.Include(p => p.Devices).AsNoTracking().OrderBy(p => p.Name).ToListAsync());

    public IActionResult Create() => View(new NetworkProfile());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description")] NetworkProfile model)
    {
        if (await Db.NetworkProfiles.AnyAsync(p => p.Name == model.Name))
            ModelState.AddModelError(nameof(model.Name), "Ya existe un perfil con ese nombre");
        if (!ModelState.IsValid) return View(model);

        Db.NetworkProfiles.Add(model);
        Audit("Crear", "Perfil", null, $"Nombre={model.Name}");
        if (!await TrySaveAsync()) return View(model);

        TempData["Ok"] = "Perfil creado.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await Db.NetworkProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description")] NetworkProfile model)
    {
        if (id != model.Id) return BadRequest();
        var entity = await Db.NetworkProfiles.FindAsync(id);
        if (entity is null) return NotFound();

        if (await Db.NetworkProfiles.AnyAsync(p => p.Name == model.Name && p.Id != id))
            ModelState.AddModelError(nameof(model.Name), "Ya existe un perfil con ese nombre");
        if (!ModelState.IsValid) return View(model);

        entity.Name = model.Name;
        entity.Description = model.Description;
        Audit("Editar", "Perfil", id, $"Nombre={model.Name}");
        if (!await TrySaveAsync()) return View(model);

        TempData["Ok"] = "Perfil actualizado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var profile = await Db.NetworkProfiles.FindAsync(id);
        if (profile is null) return NotFound();

        if (await Db.Devices.AnyAsync(d => d.NetworkProfileId == id))
        {
            TempData["Error"] = "No se puede eliminar: el perfil tiene dispositivos asociados. Elimínalos primero.";
            return RedirectToAction(nameof(Index));
        }

        Db.NetworkProfiles.Remove(profile);
        Audit("Eliminar", "Perfil", id, $"Nombre={profile.Name}");
        if (await TrySaveAsync()) TempData["Ok"] = "Perfil eliminado.";
        return RedirectToAction(nameof(Index));
    }
}

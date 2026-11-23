using CompiladorRedes.Core;
using CompiladorRedes.Web.Data;
using CompiladorRedes.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompiladorRedes.Web.Controllers;

public class RoutesController : AppController
{
    private const string Fields = "DeviceId,Network,PrefixLength,NextHop";

    public RoutesController(AppDbContext db, ILogger<RoutesController> log) : base(db, log) { }

    public async Task<IActionResult> Create(int deviceId)
    {
        var device = await Db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == deviceId);
        if (device is null) return NotFound();
        ViewBag.DeviceName = device.Name;
        return View(new RouteDefinition { DeviceId = deviceId, Network = "0.0.0.0", PrefixLength = 0 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Fields)] RouteDefinition model)
    {
        var device = await Db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == model.DeviceId);
        if (device is null) return NotFound();
        ViewBag.DeviceName = device.Name;

        await ValidateAsync(model);
        if (!ModelState.IsValid) return View(model);

        model.Network = Ipv4.Normalize(model.Network);
        model.NextHop = Ipv4.Normalize(model.NextHop);
        Db.RouteDefinitions.Add(model);
        Audit("Crear", "Ruta", null, $"{device.Name}: {model.Network}/{model.PrefixLength} via {model.NextHop}");
        if (!await TrySaveAsync()) return View(model);

        TempData["Ok"] = "Ruta agregada.";
        return RedirectToAction("Details", "Devices", new { id = model.DeviceId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await Db.RouteDefinitions.Include(r => r.Device).AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (model is null) return NotFound();
        ViewBag.DeviceName = model.Device?.Name;
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id," + Fields)] RouteDefinition model)
    {
        if (id != model.Id) return BadRequest();
        var entity = await Db.RouteDefinitions.Include(r => r.Device).FirstOrDefaultAsync(r => r.Id == id);
        if (entity is null) return NotFound();

        model.DeviceId = entity.DeviceId;
        ViewBag.DeviceName = entity.Device?.Name;

        await ValidateAsync(model);
        if (!ModelState.IsValid) return View(model);

        entity.Network = Ipv4.Normalize(model.Network);
        entity.PrefixLength = model.PrefixLength;
        entity.NextHop = Ipv4.Normalize(model.NextHop);
        Audit("Editar", "Ruta", id, $"{entity.Device?.Name}: {entity.Network}/{entity.PrefixLength} via {entity.NextHop}");
        if (!await TrySaveAsync()) return View(model);

        TempData["Ok"] = "Ruta actualizada.";
        return RedirectToAction("Details", "Devices", new { id = entity.DeviceId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await Db.RouteDefinitions.FindAsync(id);
        if (entity is null) return NotFound();
        int deviceId = entity.DeviceId;

        Db.RouteDefinitions.Remove(entity);
        Audit("Eliminar", "Ruta", id, $"{entity.Network}/{entity.PrefixLength} via {entity.NextHop}");
        if (await TrySaveAsync()) TempData["Ok"] = "Ruta eliminada.";
        return RedirectToAction("Details", "Devices", new { id = deviceId });
    }

    private async Task ValidateAsync(RouteDefinition model)
    {
        var rows = await Db.InterfaceDefinitions.AsNoTracking()
            .Where(i => i.DeviceId == model.DeviceId)
            .Select(i => new { i.IpAddress, i.PrefixLength }).ToListAsync();
        var interfaces = rows.Select(r => (r.IpAddress, r.PrefixLength)).ToList();

        var problem = NetworkRules.ValidateRoute(model.Network, model.PrefixLength, model.NextHop, interfaces);
        if (problem is not null) ModelState.AddModelError(problem.Field, problem.Message);

        string network = Ipv4.Normalize(model.Network ?? "");
        string nextHop = Ipv4.Normalize(model.NextHop ?? "");
        if (await Db.RouteDefinitions.AnyAsync(r => r.DeviceId == model.DeviceId && r.Network == network &&
                r.PrefixLength == model.PrefixLength && r.NextHop == nextHop && r.Id != model.Id))
            ModelState.AddModelError(nameof(model.NextHop), "Esa ruta ya existe en el dispositivo");
    }
}

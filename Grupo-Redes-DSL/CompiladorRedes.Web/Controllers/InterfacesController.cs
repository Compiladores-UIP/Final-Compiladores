using CompiladorRedes.Core;
using CompiladorRedes.Web.Data;
using CompiladorRedes.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompiladorRedes.Web.Controllers;

public class InterfacesController : AppController
{
    private const string Fields = "DeviceId,Name,IpAddress,PrefixLength,Description,IsShutdown";

    public InterfacesController(AppDbContext db, ILogger<InterfacesController> log) : base(db, log) { }

    public async Task<IActionResult> Create(int deviceId)
    {
        var device = await Db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == deviceId);
        if (device is null) return NotFound();
        ViewBag.DeviceName = device.Name;
        return View(new InterfaceDefinition { DeviceId = deviceId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Fields)] InterfaceDefinition model)
    {
        var device = await Db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == model.DeviceId);
        if (device is null) return NotFound();
        ViewBag.DeviceName = device.Name;

        await ValidateAsync(model);
        if (!ModelState.IsValid) return View(model);

        model.IpAddress = Ipv4.Normalize(model.IpAddress);
        Db.InterfaceDefinitions.Add(model);
        Audit("Crear", "Interfaz", null, $"{device.Name}/{model.Name} {model.IpAddress}/{model.PrefixLength}");
        if (!await TrySaveAsync()) return View(model);

        TempData["Ok"] = "Interfaz agregada.";
        return RedirectToAction("Details", "Devices", new { id = model.DeviceId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await Db.InterfaceDefinitions.Include(i => i.Device).AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        if (model is null) return NotFound();
        ViewBag.DeviceName = model.Device?.Name;
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id," + Fields)] InterfaceDefinition model)
    {
        if (id != model.Id) return BadRequest();
        var entity = await Db.InterfaceDefinitions.Include(i => i.Device).FirstOrDefaultAsync(i => i.Id == id);
        if (entity is null) return NotFound();

        model.DeviceId = entity.DeviceId;           // una interfaz no cambia de dispositivo
        ViewBag.DeviceName = entity.Device?.Name;

        await ValidateAsync(model);
        if (!ModelState.IsValid) return View(model);

        entity.Name = model.Name;
        entity.IpAddress = Ipv4.Normalize(model.IpAddress);
        entity.PrefixLength = model.PrefixLength;
        entity.Description = model.Description;
        entity.IsShutdown = model.IsShutdown;
        Audit("Editar", "Interfaz", id, $"{entity.Device?.Name}/{model.Name} {entity.IpAddress}/{model.PrefixLength}");
        if (!await TrySaveAsync()) return View(model);

        TempData["Ok"] = "Interfaz actualizada.";
        return RedirectToAction("Details", "Devices", new { id = entity.DeviceId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await Db.InterfaceDefinitions.FindAsync(id);
        if (entity is null) return NotFound();
        int deviceId = entity.DeviceId;

        Db.InterfaceDefinitions.Remove(entity);
        Audit("Eliminar", "Interfaz", id, $"{entity.Name} {entity.IpAddress}/{entity.PrefixLength}");
        if (await TrySaveAsync()) TempData["Ok"] = "Interfaz eliminada.";
        return RedirectToAction("Details", "Devices", new { id = deviceId });
    }

    // Las mismas reglas que usa el compilador (NetworkRules) validan el formulario.
    private async Task ValidateAsync(InterfaceDefinition model)
    {
        var problem = NetworkRules.ValidateInterfaceAddress(model.IpAddress, model.PrefixLength);
        if (problem is not null) ModelState.AddModelError(problem.Field, problem.Message);

        if (await Db.InterfaceDefinitions.AnyAsync(i => i.DeviceId == model.DeviceId && i.Name == model.Name && i.Id != model.Id))
            ModelState.AddModelError(nameof(model.Name), "Ya existe una interfaz con ese nombre en el dispositivo");

        if (problem is null && Ipv4.TryParse(model.IpAddress, out var ip))
        {
            var others = await Db.InterfaceDefinitions.AsNoTracking()
                .Where(i => i.DeviceId == model.DeviceId && i.Id != model.Id).ToListAsync();
            foreach (var other in others)
            {
                if (Ipv4.TryParse(other.IpAddress, out var otherIp) &&
                    NetworkRules.Overlap(ip, model.PrefixLength, otherIp, other.PrefixLength))
                {
                    ModelState.AddModelError(nameof(model.IpAddress),
                        $"La subred se solapa con la de {other.Name} ({other.IpAddress}/{other.PrefixLength})");
                    break;
                }
            }
        }
    }
}

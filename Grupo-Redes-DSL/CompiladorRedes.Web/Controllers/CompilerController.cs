using CompiladorRedes.Core;
using CompiladorRedes.Web.Data;
using CompiladorRedes.Web.Models;
using CompiladorRedes.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CompiladorRedes.Web.Controllers;

public class CompilerController : AppController
{
    private const string Sample =
        "# Ejemplo: un router con dos interfaces y una ruta por defecto\n" +
        "EQUIPO R1 {\n" +
        "  PUERTO G0/0 IP 192.168.10.1/24 DESCRIPCION \"LAN oficina\"\n" +
        "  PUERTO G0/1 IP 10.0.0.1/30\n" +
        "  CAMINO 0.0.0.0/0 VIA 192.168.10.254\n" +
        "}\n";

    private readonly ILogger<CompilerController> _logger;

    public CompilerController(AppDbContext db, ILogger<CompilerController> log) : base(db, log) { _logger = log; }

    public async Task<IActionResult> Index() =>
        View(await WithProfilesAsync(new CompilerViewModel { Source = Sample }));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Compile(CompilerViewModel vm)
    {
        if (!ModelState.IsValid) return View("Index", await WithProfilesAsync(vm));

        vm.Result = NetworkCompiler.Compile(vm.Source);

        // Cada ejecución queda registrada (con sus errores), sea exitosa o no.
        var record = ConfigurationFactory.Create(vm.Result, vm.Source, null, User.Identity?.Name ?? "anónimo");
        Db.GeneratedConfigurations.Add(record);
        if (await TrySaveAsync()) vm.ConfigurationId = record.Id;

        return View("Index", await WithProfilesAsync(vm));
    }

    /// <summary>Compila y, si no hay errores, crea/actualiza los dispositivos del DSL en el inventario del perfil.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(CompilerViewModel vm)
    {
        if (!ModelState.IsValid) return View("Index", await WithProfilesAsync(vm));

        vm.Result = NetworkCompiler.Compile(vm.Source);

        if (vm.ProfileId is null || !await Db.NetworkProfiles.AnyAsync(p => p.Id == vm.ProfileId))
        {
            ModelState.AddModelError(nameof(vm.ProfileId), "Elige un perfil de red para importar.");
            return View("Index", await WithProfilesAsync(vm));
        }
        if (!vm.Result.Success || vm.Result.Ast is null)
        {
            TempData["Error"] = "Corrige los errores del compilador antes de importar al inventario.";
            return View("Index", await WithProfilesAsync(vm));
        }

        int profileId = vm.ProfileId.Value;
        int created = 0, updated = 0;

        // Operación de varios pasos: todo o nada (transacción).
        await using var tx = await Db.Database.BeginTransactionAsync();
        try
        {
            var pairs = new List<(Device Dev, DeviceNode Node)>();
            foreach (var node in vm.Result.Ast.Devices)
            {
                var dev = await Db.Devices.Include(d => d.Interfaces).Include(d => d.Routes)
                    .FirstOrDefaultAsync(d => d.NetworkProfileId == profileId && d.Name == node.Name);

                if (dev is null)
                {
                    dev = new Device { Name = node.Name, NetworkProfileId = profileId };
                    Db.Devices.Add(dev);
                    created++;
                }
                else
                {
                    Db.InterfaceDefinitions.RemoveRange(dev.Interfaces);
                    Db.RouteDefinitions.RemoveRange(dev.Routes);
                    updated++;
                }
                pairs.Add((dev, node));
            }
            await Db.SaveChangesAsync(); // paso 1: dispositivos nuevos y limpieza de los existentes

            foreach (var (dev, node) in pairs)
            {
                foreach (var i in node.Interfaces)
                    Db.InterfaceDefinitions.Add(new InterfaceDefinition
                    {
                        DeviceId = dev.Id, Name = i.Name, IpAddress = Ipv4.Normalize(i.Address),
                        PrefixLength = i.Prefix, Description = i.Description, IsShutdown = i.Shutdown,
                    });
                foreach (var r in node.Routes)
                    Db.RouteDefinitions.Add(new RouteDefinition
                    {
                        DeviceId = dev.Id, Network = Ipv4.Normalize(r.Network),
                        PrefixLength = r.Prefix, NextHop = Ipv4.Normalize(r.NextHop),
                    });
            }

            var record = ConfigurationFactory.Create(vm.Result, vm.Source, null, User.Identity?.Name ?? "anónimo");
            Db.GeneratedConfigurations.Add(record);
            Audit("Importar", "Perfil", profileId, $"Dispositivos creados={created}, actualizados={updated}");
            await Db.SaveChangesAsync();   // paso 2: interfaces, rutas, historial y auditoría
            await tx.CommitAsync();

            TempData["Ok"] = $"Importación completa: {created} dispositivo(s) creado(s), {updated} actualizado(s).";
            return RedirectToAction("Index", "Devices");
        }
        catch (DbUpdateException ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Error al importar al inventario");
            TempData["Error"] = "No se pudo importar: la base de datos rechazó la operación. No se guardó ningún cambio.";
            return View("Index", await WithProfilesAsync(vm));
        }
    }

    private async Task<CompilerViewModel> WithProfilesAsync(CompilerViewModel vm)
    {
        vm.Profiles = await Db.NetworkProfiles.AsNoTracking().OrderBy(p => p.Name)
            .Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToListAsync();
        return vm;
    }
}

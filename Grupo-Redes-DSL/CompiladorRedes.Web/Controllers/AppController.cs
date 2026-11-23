using CompiladorRedes.Web.Data;
using CompiladorRedes.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompiladorRedes.Web.Controllers;

/// <summary>Base de los controladores protegidos: guardado seguro y auditoría.</summary>
[Authorize]
public abstract class AppController : Controller
{
    public const string AdminRole = "Administrador";

    protected readonly AppDbContext Db;
    private readonly ILogger _log;

    protected AppController(AppDbContext db, ILogger log)
    {
        Db = db;
        _log = log;
    }

    /// <summary>Guarda cambios; si la BD rechaza la operación, registra el detalle y muestra un mensaje controlado.</summary>
    protected async Task<bool> TrySaveAsync()
    {
        try
        {
            await Db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex)
        {
            _log.LogError(ex, "Error al guardar cambios");
            TempData["Error"] = "No se pudo guardar: la base de datos rechazó la operación (¿dato duplicado o con dependencias?).";
            return false;
        }
    }

    protected void Audit(string action, string entity, int? id, string? detail) =>
        Db.AuditLogs.Add(AuditLog.Of(User.Identity?.Name ?? "anónimo", action, entity, id?.ToString(), detail));
}

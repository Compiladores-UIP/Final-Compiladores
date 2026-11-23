using CompiladorRedes.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CompiladorRedes.Web.Controllers;

[Authorize(Roles = AppController.AdminRole)]
public class AuditController : AppController
{
    public AuditController(AppDbContext db, ILogger<AuditController> log) : base(db, log) { }

    public async Task<IActionResult> Index() =>
        View(await Db.AuditLogs.AsNoTracking().OrderByDescending(a => a.Timestamp).Take(200).ToListAsync());
}

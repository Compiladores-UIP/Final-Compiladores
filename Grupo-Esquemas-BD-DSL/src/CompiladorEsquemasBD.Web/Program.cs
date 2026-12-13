using CompiladorEsquemasBD.Core;
using CompiladorEsquemasBD.Web.Data;
using CompiladorEsquemasBD.Web.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Base de datos: SQLite (por defecto, no requiere instalar nada) o SQL Server.
// Para usar SQL Server cambie "BaseDatos:Proveedor" a "SqlServer" en appsettings.json.
var proveedor = builder.Configuration["BaseDatos:Proveedor"] ?? "Sqlite";
builder.Services.AddDbContext<CompiladorDbContext>(opciones =>
{
    if (proveedor.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
        opciones.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
    else
        opciones.UseSqlite(builder.Configuration.GetConnectionString("Sqlite"));
});

// El compilador no guarda estado entre compilaciones: una sola instancia sirve a todas las peticiones.
builder.Services.AddSingleton<Compilador>();
builder.Services.AddSingleton<EjecutorSqlite>();
builder.Services.AddScoped<ServicioCompilacion>();

var app = builder.Build();

// Crea las tablas y carga los ejemplos la primera vez.
await InicializadorDatos.InicializarAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.RateLimiting;
using Forja.Api.Compiler;
using Forja.Api.Data;
using Forja.Api.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder=WebApplication.CreateBuilder(args);
var hosted = builder.Configuration.GetValue<bool>("Hosted");
var originKey = builder.Configuration["OriginKey"];
if (hosted && (originKey is null || originKey.Length < 32 || string.IsNullOrWhiteSpace(builder.Configuration["WriteKey"])))
    throw new InvalidOperationException("Hosted requiere OriginKey y WriteKey configuradas en el servidor.");
var originHash = originKey is null ? null : SHA256.HashData(Encoding.UTF8.GetBytes(originKey));
builder.WebHost.ConfigureKestrel(o=>o.Limits.MaxRequestBodySize=65536);
var secretDirectory=Path.Combine(builder.Environment.ContentRootPath,".local");Directory.CreateDirectory(secretDirectory);
string secretPath=Path.Combine(secretDirectory,"write-key.txt");
if(string.IsNullOrWhiteSpace(builder.Configuration["WriteKey"])){
    if(!File.Exists(secretPath))await File.WriteAllTextAsync(secretPath,Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
    builder.Configuration["WriteKey"]=(await File.ReadAllTextAsync(secretPath)).Trim();
}
if(builder.Configuration["WriteKey"]!.Length<32)throw new InvalidOperationException("WriteKey requiere al menos 32 caracteres.");
builder.Services.AddDbContext<StudioDb>(o=>o.UseSqlServer(builder.Configuration.GetConnectionString("Sql")));
builder.Services.AddSingleton<ProjectGenerator>();builder.Services.AddSingleton<RuntimeManager>();
builder.Services.AddHttpClient("runtime",c=>c.Timeout=TimeSpan.FromSeconds(180))
    .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false});
builder.Services.AddRateLimiter(options=>{
    options.RejectionStatusCode=429;
    options.AddPolicy("compile",_=>RateLimitPartition.GetConcurrencyLimiter("compile",_=>new ConcurrencyLimiterOptions{PermitLimit=1,QueueLimit=0}));
    if(hosted) options.GlobalLimiter=PartitionedRateLimiter.Create<HttpContext,string>(_=>RateLimitPartition.GetFixedWindowLimiter("origin",_=>new FixedWindowRateLimiterOptions{PermitLimit=600,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
});
builder.Services.AddProblemDetails();builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o=>{
    o.SwaggerDoc("v1",new OpenApiInfo{Title="Forja · Administración y compilador",Version="v1",Description="Definiciones versionadas, compilaciones, artefactos y ejecución real sobre SQL Server. Escrituras con X-Api-Key."});
    o.AddSecurityDefinition("ApiKey",new OpenApiSecurityScheme{Type=SecuritySchemeType.ApiKey,In=ParameterLocation.Header,Name="X-Api-Key"});
    o.AddSecurityRequirement(new OpenApiSecurityRequirement{{new OpenApiSecurityScheme{Reference=new OpenApiReference{Type=ReferenceType.SecurityScheme,Id="ApiKey"}},Array.Empty<string>()}});
});
ApiKeySecurity.Register(builder.Services);
var app=builder.Build();
if (originHash != null) app.Use(async (context,next)=>{
    var supplied=context.Request.Headers["X-Forja-Origin-Key"];
    if(supplied.Count!=1 || !CryptographicOperations.FixedTimeEquals(originHash,SHA256.HashData(Encoding.UTF8.GetBytes(supplied.ToString())))){
        context.Response.StatusCode=403;
        return;
    }
    await next(context);
});
app.UseExceptionHandler(error=>error.Run(async ctx=>{
    var e=ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
    int status=e switch{ApiFailure f=>f.Status,DslException=>422,DbUpdateConcurrencyException=>409,DbUpdateException=>409,SqlException=>503,BadHttpRequestException=>400,_=>500};
    if(status>=500)app.Logger.LogError(e,"Request failed: {TraceId}",ctx.TraceIdentifier);
    string detail=e switch{ApiFailure or DslException=>e.Message,DbUpdateConcurrencyException=>"La definición cambió. Recarga antes de guardar.",DbUpdateException=>"Conflicto de integridad: nombre, ruta o versión duplicada.",SqlException=>"SQL Server no está disponible. Comprueba la conexión del servidor.",BadHttpRequestException=>"Solicitud JSON inválida o demasiado grande.",_=>"Error interno. Consulta los registros del servidor con el identificador de seguimiento."};
    await Results.Problem(statusCode:status,title:"No se pudo completar la operación",detail:detail,extensions:new Dictionary<string,object?>{{"traceId",ctx.TraceIdentifier}}).ExecuteAsync(ctx);
}));
app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.UseRateLimiter();
app.UseSwagger(o=>o.PreSerializeFilters.Add((doc,req)=>doc.Servers=[new OpenApiServer{Url=req.Headers.ContainsKey("X-Forja-Proxy")?"/backend":"/"}]));
app.UseSwaggerUI(o=>o.SwaggerEndpoint("v1/swagger.json","Forja · Administración"));

app.MapGet("/health",(StudioDb db)=>DatabaseHealth.Check(db));
app.MapPost("/admin/auth/verify",()=>Results.Ok(new{authorized=true})).RequireAuthorization();
app.MapGet("/admin/resources",async(StudioDb db)=>Results.Ok(await db.Resources.OrderBy(x=>x.Id).Select(x=>new{x.Id,x.Name,x.Source,x.Route,x.Status,x.Version,x.PublishedCompilationId,x.UpdatedAt}).ToListAsync()));
app.MapGet("/admin/resources/{id:int}",async(int id,StudioDb db,RuntimeManager manager)=>{
    var r=await db.Resources.Include(x=>x.Fields).Include(x=>x.Endpoints).AsSplitQuery().SingleOrDefaultAsync(x=>x.Id==id)??throw new ApiFailure(404,"Definición no encontrada.");
    return Results.Ok(new{r.Id,r.Name,r.Source,r.Route,r.Status,r.Version,r.PublishedCompilationId,r.UpdatedAt,r.Fields,r.Endpoints,runtime=manager.Status(id)});
});
app.MapPost("/admin/resources",async(DefinitionInput input,StudioDb db,RuntimeManager manager)=>{
    Validate(input);DslCompiler.ValidateResourceName(input.Name);var parsed=DslCompiler.Compile($"RECURSO {input.Name} {{ id: entero }} OPERACIONES {{ GET }}");
    await manager.Gate.WaitAsync();try{
        if(await db.Resources.AnyAsync(x=>x.Name==input.Name || x.Route==parsed.Ast.Route))throw new ApiFailure(409,"Ya existe un recurso con ese nombre o ruta.");
        var r=new ResourceDefinition{Name=input.Name,Source=input.Source,Route=parsed.Ast.Route};r.Sources.Add(new(){Version=1,Source=input.Source});db.Resources.Add(r);await db.SaveChangesAsync();
        return Results.Created($"/admin/resources/{r.Id}",new{r.Id,r.Name,r.Source,r.Route,r.Status,r.Version,r.PublishedCompilationId,r.UpdatedAt});
    }finally{manager.Gate.Release();}
}).RequireAuthorization();
app.MapPut("/admin/resources/{id:int}",async(int id,DefinitionInput input,StudioDb db,RuntimeManager manager)=>{
    Validate(input);DslCompiler.ValidateResourceName(input.Name);var parsed=DslCompiler.Compile($"RECURSO {input.Name} {{ id: entero }} OPERACIONES {{ GET }}");
    await manager.Gate.WaitAsync();try{
        var r=await db.Resources.FindAsync(id)??throw new ApiFailure(404,"Definición no encontrada.");
        if(input.Version!=r.Version)throw new ApiFailure(409,"Versión desactualizada. Recarga la definición antes de guardar.");
        if(r.PublishedCompilationId!=null && r.Name!=input.Name)throw new ApiFailure(409,"Un recurso publicado conserva su nombre para proteger sus tablas.");
        if(await db.Resources.AnyAsync(x=>x.Id!=id && (x.Name==input.Name || x.Route==parsed.Ast.Route)))throw new ApiFailure(409,"Nombre o ruta ya utilizados.");
        r.Name=input.Name;r.Source=input.Source;r.Route=parsed.Ast.Route;r.Status="Borrador";r.Version++;r.UpdatedAt=DateTime.UtcNow;
        db.Sources.Add(new(){ResourceDefinitionId=id,Version=r.Version,Source=input.Source});await db.SaveChangesAsync();return Results.Ok(new{r.Id,r.Name,r.Source,r.Route,r.Status,r.Version,r.PublishedCompilationId,r.UpdatedAt});
    }finally{manager.Gate.Release();}
}).RequireAuthorization();
app.MapDelete("/admin/resources/{id:int}",async(int id,bool? confirm,StudioDb db,RuntimeManager manager)=>{
    if(confirm!=true)throw new ApiFailure(400,"Confirma la eliminación con ?confirm=true.");
    await manager.Gate.WaitAsync();try{
        var r=await db.Resources.FindAsync(id)??throw new ApiFailure(404,"Definición no encontrada.");
        if(r.Status!="Borrador" || r.PublishedCompilationId!=null)throw new ApiFailure(409,"Solo pueden eliminarse borradores que nunca se hayan publicado.");
        db.Resources.Remove(r);await db.SaveChangesAsync();return Results.NoContent();
    }finally{manager.Gate.Release();}
}).RequireAuthorization();
app.MapGet("/admin/resources/{id:int}/sources",async(int id,StudioDb db)=>Results.Ok(await db.Sources.Where(x=>x.ResourceDefinitionId==id).OrderByDescending(x=>x.Version).Select(x=>new{x.Id,x.Version,x.Source,x.CreatedAt}).ToListAsync()));
app.MapPost("/admin/resources/{id:int}/compile",async(int id,RuntimeManager runtime)=>Results.Ok(await runtime.Compile(id))).RequireAuthorization().RequireRateLimiting("compile");
app.MapGet("/admin/resources/{id:int}/result",async(int id,StudioDb db)=>{
    var r=await db.Resources.FindAsync(id)??throw new ApiFailure(404,"Definición no encontrada.");
    if(r.PublishedCompilationId is not int published)return Results.NoContent();
    var c=await db.Compilations.FindAsync(published);return Results.Content(c!.ResultJson,"application/json");
});
app.MapGet("/admin/endpoints",async(StudioDb db)=>Results.Ok(await db.Endpoints.OrderBy(x=>x.ResourceDefinitionId).ThenBy(x=>x.Method).ToListAsync()));
app.MapGet("/admin/compilations",async(StudioDb db)=>Results.Ok(await db.Compilations.OrderByDescending(x=>x.Id).Take(200).Select(x=>new{x.Id,x.ResourceDefinitionId,name=db.Resources.Where(r=>r.Id==x.ResourceDefinitionId).Select(r=>r.Name).FirstOrDefault(),x.SourceVersion,x.State,x.Diagnostics,x.CreatedAt,artifactCount=x.Artifacts.Count}).ToListAsync()));
app.MapGet("/admin/compilations/{id:int}",async(int id,StudioDb db)=>{
    var c=await db.Compilations.Include(x=>x.Artifacts).SingleOrDefaultAsync(x=>x.Id==id)??throw new ApiFailure(404,"Compilación no encontrada.");
    return Results.Ok(new{c.Id,c.ResourceDefinitionId,c.SourceVersion,c.Source,c.State,c.Diagnostics,c.CreatedAt,result=string.IsNullOrEmpty(c.ResultJson)?(JsonElement?)null:JsonSerializer.Deserialize<JsonElement>(c.ResultJson),artifacts=c.Artifacts.Select(a=>new{a.Id,a.Name,a.Content})});
});
app.MapGet("/admin/compilations/{id:int}/download",async(int id,StudioDb db)=>{
    var artifacts=await db.Artifacts.Where(x=>x.CompilationId==id).ToListAsync();if(artifacts.Count==0)throw new ApiFailure(404,"No hay artefactos para esta compilación.");
    using var output=new MemoryStream();using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true))foreach(var a in artifacts){var entry=zip.CreateEntry(ArtifactPath.Validate(a.Name));await using var writer=new StreamWriter(entry.Open());await writer.WriteAsync(a.Content);}
    return Results.File(output.ToArray(),"application/zip",$"Forja-compilation-{id}.zip");
});
app.MapGet("/admin/resources/{id:int}/runtime",async(int id,RuntimeManager runtime)=>{await runtime.EnsureRunning(id);return Results.Ok(runtime.Status(id));});

app.MapMethods("/api/{resource}/{**rest}",["GET","POST","PUT","DELETE"],async(HttpContext context,string resource,string? rest,StudioDb db,RuntimeManager runtime,IHttpClientFactory clients)=>{
    if (!Regex.IsMatch(resource,@"\A[a-zA-Z][a-zA-Z0-9_]{0,65}\z") || (!string.IsNullOrEmpty(rest) && (!int.TryParse(rest,out var id) || id<=0 || rest!=id.ToString(System.Globalization.CultureInfo.InvariantCulture))))
        throw new ApiFailure(404,"Ruta de recurso no encontrada.");
    if(context.Request.Method!="GET" && context.User.Identity?.IsAuthenticated!=true){context.Response.StatusCode=401;await context.Response.WriteAsJsonAsync(new{status=401,title="Escritura protegida",detail="Envía una credencial X-Api-Key válida."});return;}
    if(context.Request.Method is "POST" or "PUT" && !context.Request.HasJsonContentType())
        throw new ApiFailure(415,"Se requiere un cuerpo JSON.");
    var r=await db.Resources.AsNoTracking().SingleOrDefaultAsync(x=>x.Route=="/api/"+resource)??throw new ApiFailure(404,"Ruta de recurso no encontrada.");
    if(!await db.Endpoints.AnyAsync(x=>x.ResourceDefinitionId==r.Id && x.Method==context.Request.Method))throw new ApiFailure(405,"Operación no declarada en el DSL publicado.");
    var process=await runtime.EnsureRunning(r.Id);await Forward(context,clients,process.Port,context.Request.Path+context.Request.QueryString);
}).ExcludeFromDescription();
app.MapGet("/runtime/{id:int}/{**path}",async(HttpContext context,int id,string? path,RuntimeManager runtime,IHttpClientFactory clients)=>{
    if(path==null || !Regex.IsMatch(path,@"\A(?:health|swagger/(?:[a-zA-Z0-9_-]+\.(?:js|css|png|html)|v1/swagger\.json))\z"))throw new ApiFailure(404,"Documento no encontrado.");
    var process=await runtime.EnsureRunning(id);await Forward(context,clients,process.Port,"/"+path+context.Request.QueryString);
}).ExcludeFromDescription();
await using(var scope=app.Services.CreateAsyncScope()){
    var db=scope.ServiceProvider.GetRequiredService<StudioDb>();await db.Database.MigrateAsync();
    await db.Compilations.Where(c=>c.State=="Compilando" || c.State=="Construida").ExecuteUpdateAsync(update=>update.SetProperty(c=>c.State,"Error").SetProperty(c=>c.Diagnostics,"Ejecución interrumpida por reinicio. Los artefactos preparados se conservaron; recompila para continuar."));
    var publishedReads=await db.Endpoints.Where(e=>e.Method=="GET").ToListAsync();
    foreach(var endpoint in publishedReads.Where(e=>!e.Path.EndsWith("/{id}",StringComparison.Ordinal)))
        if(!publishedReads.Any(e=>e.Path==endpoint.Path+"/{id}"))
            db.Endpoints.Add(new EndpointDefinition{ResourceDefinitionId=endpoint.ResourceDefinitionId,Method="GET",Path=endpoint.Path+"/{id}"});
    await db.SaveChangesAsync();
    if(!await db.Resources.AnyAsync()){
        string source="RECURSO Producto {\n  id: entero\n  nombre: texto\n  precio: decimal\n  stock: entero\n  activo: booleano\n}\n\nOPERACIONES { GET POST PUT DELETE }";
        var r=new ResourceDefinition{Name="Producto",Source=source,Route="/api/productos"};r.Sources.Add(new(){Source=source,Version=1});db.Resources.Add(r);await db.SaveChangesAsync();
    }
}
app.Lifetime.ApplicationStopping.Register(()=>app.Services.GetRequiredService<RuntimeManager>().Dispose());
app.Run();

static void Validate(DefinitionInput input){if(string.IsNullOrWhiteSpace(input.Name)||input.Name.Length>64||string.IsNullOrWhiteSpace(input.Source)||input.Source.Length>24000)throw new ApiFailure(400,"Nombre y fuente requeridos (máximo 64 y 24000 caracteres).");}
static async Task Forward(HttpContext ctx,IHttpClientFactory clients,int port,string path){
    using var request=new HttpRequestMessage(new HttpMethod(ctx.Request.Method),$"http://127.0.0.1:{port}"+path);
    if(ctx.Request.Method is "POST" or "PUT"){request.Content=new StreamContent(ctx.Request.Body);request.Content.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");}
    if(ctx.Request.Headers.TryGetValue("X-Api-Key",out var key))request.Headers.TryAddWithoutValidation("X-Api-Key",key.ToString());
    using var response=await clients.CreateClient("runtime").SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ctx.RequestAborted);
    ctx.Response.StatusCode=(int)response.StatusCode;
    if(response.Content.Headers.ContentType!=null)ctx.Response.ContentType=response.Content.Headers.ContentType.ToString();
    if(response.Headers.Location!=null)ctx.Response.Headers.Location=response.Headers.Location.ToString();
    if(ctx.Request.Path.Value?.EndsWith("/swagger/v1/swagger.json",StringComparison.Ordinal)==true && response.IsSuccessStatusCode){
        var json=System.Text.Json.Nodes.JsonNode.Parse(await response.Content.ReadAsStringAsync());
        if(json!=null){json["servers"]=JsonSerializer.SerializeToNode(new[]{new{url=ctx.Request.Headers.ContainsKey("X-Forja-Proxy")?"/backend":"/"}});await ctx.Response.WriteAsync(json.ToJsonString());return;}
    }
    await response.Content.CopyToAsync(ctx.Response.Body,ctx.RequestAborted);
}
public record DefinitionInput(string Name,string Source,int? Version);

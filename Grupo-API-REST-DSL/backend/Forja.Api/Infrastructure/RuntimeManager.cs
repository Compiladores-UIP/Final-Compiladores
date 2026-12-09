using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Forja.Api.Compiler;
using Forja.Api.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Forja.Api.Infrastructure;

public class ApiFailure(int status, string message):Exception(message) { public int Status=>status; }
public sealed record Runtime(Process Process,int Port,int CompilationId,StringBuilder Log);
public sealed class RuntimeManager(IServiceScopeFactory scopes,ProjectGenerator generator,IConfiguration config,IWebHostEnvironment env,ILogger<RuntimeManager> logger):IDisposable
{
    public SemaphoreSlim Gate {get;}=new(1,1);
    private readonly ConcurrentDictionary<int,Runtime> runtimes=new();
    private bool disposed;
    private string Root=>Path.Combine(env.ContentRootPath,".generated");
    public string ProjectDirectory(int id,int compilation)=>Path.Combine(Root,$"resource-{id}",$"compilation-{compilation}");
    public string Connection(int id){var b=new SqlConnectionStringBuilder(config.GetConnectionString("Sql")){InitialCatalog=$"Forja_Resource_{id}"};return b.ConnectionString;}
    private static ProcessStartInfo Command(string dir,params string[] args){var info=new ProcessStartInfo("dotnet"){WorkingDirectory=dir,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};foreach(var arg in args)info.ArgumentList.Add(arg);info.Environment["DOTNET_NOLOGO"]="1";info.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"]="1";return info;}
    private static void Append(StringBuilder log,string? line){if(line==null)return;lock(log){if(log.Length>100000)log.Remove(0,50000);log.AppendLine(line);}}
    private static async Task<string> Run(ProcessStartInfo info,int seconds=180)
    {
        using var process=new Process{StartInfo=info};var output=new StringBuilder();
        process.OutputDataReceived+=(_,e)=>Append(output,e.Data);process.ErrorDataReceived+=(_,e)=>Append(output,e.Data);
        process.Start();process.BeginOutputReadLine();process.BeginErrorReadLine();
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        try{await process.WaitForExitAsync(timeout.Token);process.WaitForExit();}catch(OperationCanceledException){process.Kill(true);throw new ApiFailure(504,"La construcción excedió el tiempo permitido.");}
        if(process.ExitCode!=0)throw new ApiFailure(422,"Falló la construcción del proyecto generado:\n"+output);
        return output.ToString();
    }
    private async Task<Runtime> Launch(int id,int compilation,string dir)
    {
        using var socket=new TcpListener(IPAddress.Loopback,0);socket.Start();int port=((IPEndPoint)socket.LocalEndpoint).Port;socket.Stop();
        var info=Command(dir,Path.Combine(dir,"bin","Debug","net10.0","Generated.dll"));
        info.Environment["ASPNETCORE_URLS"]=$"http://127.0.0.1:{port}";
        info.Environment["ConnectionStrings__Sql"]=Connection(id);info.Environment["WriteKey"]=config["WriteKey"];
        var process=new Process{StartInfo=info};var log=new StringBuilder();
        process.OutputDataReceived+=(_,e)=>Append(log,e.Data);process.ErrorDataReceived+=(_,e)=>Append(log,e.Data);
        process.Start();process.BeginOutputReadLine();process.BeginErrorReadLine();
        using var client=new HttpClient{Timeout=TimeSpan.FromSeconds(2)};
        for(int i=0;i<100;i++){
            if(process.HasExited){process.Dispose();throw new ApiFailure(422,"La API generada no pudo iniciar:\n"+log);}
            try{using var health=await client.GetAsync($"http://127.0.0.1:{port}/health");if(health.IsSuccessStatusCode && DatabaseHealth.IsReady(await health.Content.ReadAsStringAsync()))return new(process,port,compilation,log);}catch(HttpRequestException){}catch(TaskCanceledException){}
            await Task.Delay(300);
        }
        process.Kill(true);process.Dispose();throw new ApiFailure(504,"La API generada no está disponible después de aplicar la migración.\n"+log);
    }
    public async Task<CompilerResult> Compile(int id)
    {
        await Gate.WaitAsync();
        try{
            await using var scope=scopes.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<StudioDb>();
            var resource=await db.Resources.Include(x=>x.Fields).Include(x=>x.Endpoints).AsSplitQuery().SingleOrDefaultAsync(x=>x.Id==id)??throw new ApiFailure(404,"Definición no encontrada.");
            var execution=new Compilation{ResourceDefinitionId=id,SourceVersion=resource.Version,Source=resource.Source};db.Compilations.Add(execution);await db.SaveChangesAsync();
            Runtime? unpublished = null;
            try{
                var result=DslCompiler.Compile(resource.Source);
                if(result.Ast.Name!=resource.Name)throw new DslException("El nombre del DSL debe coincidir con el de la definición.");
                if(resource.PublishedCompilationId is int oldId){
                    var oldCompilation=await db.Compilations.FindAsync(oldId);
                    var oldAst=JsonSerializer.Deserialize<CompilerResult>(oldCompilation!.ResultJson,DslCompiler.Json)!.Ast;
                    foreach(var oldField in oldAst.Fields){
                        var replacement=result.Ast.Fields.SingleOrDefault(f=>f.Name==oldField.Name);
                        if(replacement==null || replacement.Type!=oldField.Type)throw new DslException($"La migración eliminaría o cambiaría el tipo de {oldField.Name}. Crea otro recurso para cambios destructivos. Puedes añadir campos y modificar operaciones conservando los datos.");
                    }
                }
                var files=generator.Generate(result.Ast);result=result with{Files=files};
                string dir=ProjectDirectory(id,execution.Id);Directory.CreateDirectory(dir);
                // Conserva las migraciones preparadas para recuperar publicaciones interrumpidas.
                var migrationBase=await db.Compilations.Where(x=>x.ResourceDefinitionId==id && x.Artifacts.Any(a=>a.Name.StartsWith("Migrations/"))).OrderByDescending(x=>x.Id).Select(x=>(int?)x.Id).FirstOrDefaultAsync();
                if(migrationBase is int previous){
                    var prior=await db.Artifacts.Where(x=>x.CompilationId==previous && x.Name.StartsWith("Migrations/")).ToListAsync();
                    foreach(var artifact in prior){var target=Path.Combine(dir,ArtifactPath.Validate(artifact.Name));Directory.CreateDirectory(Path.GetDirectoryName(target)!);await File.WriteAllTextAsync(target,artifact.Content);}
                }
                foreach(var (file,content) in files)await File.WriteAllTextAsync(Path.Combine(dir,ArtifactPath.Validate(file)),content);
                var buildLog=await Run(Command(dir,"restore","--nologo"));
                var migration=Command(dir,"ef","migrations","add",$"Revision{execution.Id}","--project","Generated.csproj","--output-dir","Migrations");migration.Environment["ConnectionStrings__Sql"]=Connection(id);
                buildLog+=await Run(Command(dir,"build","--no-restore","--nologo"));
                buildLog+=await Run(migration);
                buildLog+=await Run(Command(dir,"build","--no-restore","--nologo"));
                var script=Command(dir,"ef","migrations","script","--idempotent","--no-build","--output","migration.sql");script.Environment["ConnectionStrings__Sql"]=Connection(id);buildLog+=await Run(script);
                foreach(var path in Directory.GetFiles(Path.Combine(dir,"Migrations"),"*.cs",SearchOption.AllDirectories))files[Path.GetRelativePath(dir,path).Replace('\\','/')]=await File.ReadAllTextAsync(path);
                files["migration.sql"]=await File.ReadAllTextAsync(Path.Combine(dir,"migration.sql"));files["build.log"]=buildLog;
                execution.State="Construida";execution.ResultJson=JsonSerializer.Serialize(result,DslCompiler.Json);
                execution.Artifacts=files.Select(f=>new GeneratedArtifact{Name=f.Key,Content=f.Value}).ToList();
                await db.SaveChangesAsync();
                var runtime=await Launch(id,execution.Id,dir);
                unpublished = runtime;
                files["runtime.log"]=runtime.Log.ToString();
                execution.Artifacts.Add(new GeneratedArtifact{Name="runtime.log",Content=files["runtime.log"]});
                await using var tx=await db.Database.BeginTransactionAsync();
                db.Fields.RemoveRange(resource.Fields);db.Endpoints.RemoveRange(resource.Endpoints);await db.SaveChangesAsync();
                resource.Fields=result.Ast.Fields.Select(f=>new FieldDefinition{Name=f.Name,Type=f.Type}).ToList();
                resource.Endpoints=DslCompiler.Endpoints(result.Ast).Select(endpoint=>new EndpointDefinition{Method=endpoint.Method,Path=endpoint.Path}).ToList();
                execution.State="Completada";execution.ResultJson=JsonSerializer.Serialize(result,DslCompiler.Json);execution.Diagnostics="Tokenización, parsing, semántica, generación, dotnet build y migración SQL completados.";
                resource.Status="Compilado";resource.Route=result.Ast.Route;resource.PublishedCompilationId=execution.Id;resource.UpdatedAt=DateTime.UtcNow;
                await db.SaveChangesAsync();await tx.CommitAsync();
                if(runtimes.TryRemove(id,out var old))Stop(old);runtimes[id]=runtime;
                unpublished = null;
                return result;
            }catch(Exception e){
                if (unpublished != null) Stop(unpublished);
                db.ChangeTracker.Clear();var failed=await db.Compilations.FindAsync(execution.Id);if(failed!=null){failed.State="Error";failed.Diagnostics=e.Message;await db.SaveChangesAsync();}
                logger.LogWarning("Compilation {CompilationId} failed: {Reason}",execution.Id,e.Message);
                throw e is DslException?new ApiFailure(422,e.Message):e;
            }
        }finally{Gate.Release();}
    }
    public async Task<Runtime> EnsureRunning(int id)
    {
        if(runtimes.TryGetValue(id,out var running) && !running.Process.HasExited)return running;
        await Gate.WaitAsync();
        try{
            if(runtimes.TryGetValue(id,out running) && !running.Process.HasExited)return running;
            await using var scope=scopes.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<StudioDb>();
            var resource=await db.Resources.FindAsync(id)??throw new ApiFailure(404,"Recurso no encontrado.");
            int published=resource.PublishedCompilationId??throw new ApiFailure(409,"Compila el recurso antes de ejecutar su API.");
            string dir=ProjectDirectory(id,published);Directory.CreateDirectory(dir);
            var artifacts=await db.Artifacts.Where(x=>x.CompilationId==published).ToListAsync();
            foreach(var a in artifacts){var target=Path.Combine(dir,ArtifactPath.Validate(a.Name));Directory.CreateDirectory(Path.GetDirectoryName(target)!);await File.WriteAllTextAsync(target,a.Content);}
            await Run(Command(dir,"build","--nologo"));
            running=await Launch(id,published,dir);runtimes[id]=running;return running;
        }finally{Gate.Release();}
    }
    public object Status(int id)=>runtimes.TryGetValue(id,out var r) && !r.Process.HasExited?new {running=true,port=r.Port,compilationId=r.CompilationId}:new{running=false,port=0,compilationId=0};
    private static void Stop(Runtime runtime){try{if(!runtime.Process.HasExited)runtime.Process.Kill(true);}catch(InvalidOperationException){}finally{runtime.Process.Dispose();}}
    public void Dispose(){if(disposed)return;disposed=true;foreach(var runtime in runtimes.Values)Stop(runtime);runtimes.Clear();Gate.Dispose();}
}

using System.Text;

namespace Forja.Api.Compiler;

public class ProjectGenerator(IWebHostEnvironment env)
{
    public Dictionary<string,string> Generate(ResourceAst ast)
    {
        string Template(string name)=>File.ReadAllText(Path.Combine(env.ContentRootPath,"Templates",name+".txt"))
            .Replace("__RESOURCE__",ast.Name).Replace("__TABLE__",DslCompiler.Plural(ast.Name));
        string Property(Field f)=>char.ToUpperInvariant(f.Name[0])+f.Name[1..];
        Dictionary<string,string> types=new(){{"entero","int"},{"texto","string"},{"decimal","decimal"},{"booleano","bool"},{"fecha","DateTime"}};
        string Attributes(Field f)=>f.Type switch {"texto"=>"    [StringLength(255, MinimumLength = 1)]\n", "decimal"=>"    [Range(typeof(decimal), \"-9999999999999999.99\", \"9999999999999999.99\")]\n",_=>""};
        var model=new StringBuilder("using System.ComponentModel.DataAnnotations;\nusing System.ComponentModel.DataAnnotations.Schema;\nusing System.Text.Json.Serialization;\nusing Microsoft.EntityFrameworkCore;\n\nnamespace Generated.Models;\n\n");
        model.AppendLine($"public class {ast.Name}\n{{");
        foreach(var f in ast.Fields){
            if(f.Name=="id")model.AppendLine("    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]");
            model.Append(Attributes(f));
            if(f.Type=="decimal")model.AppendLine("    [Precision(18, 2)]");
            model.AppendLine($"    [JsonPropertyName(\"{f.Name}\")]\n    public {types[f.Type]} {Property(f)} {{ get; set; }}{(f.Type=="texto"?" = string.Empty;":"")}");
        }
        model.AppendLine("}\n\n[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]\npublic class ResourceInput : IValidatableObject\n{");
        foreach(var f in ast.Fields.Where(f=>f.Name!="id")){
            model.Append("    [Required]\n").Append(Attributes(f));
            model.AppendLine($"    [JsonPropertyName(\"{f.Name}\")]\n    public {types[f.Type]}? {Property(f)} {{ get; set; }}");
        }
        model.AppendLine("    public IEnumerable<ValidationResult> Validate(ValidationContext context)\n    {");
        foreach(var f in ast.Fields.Where(f=>f.Type=="decimal"))model.AppendLine($"        if ({Property(f)} is decimal v{Property(f)} && decimal.Round(v{Property(f)}, 2) != v{Property(f)}) yield return new ValidationResult(\"Máximo dos decimales.\", new[] {{ \"{f.Name}\" }});");
        foreach(var f in ast.Fields.Where(f=>f.Type=="texto"))model.AppendLine($"        if (string.IsNullOrWhiteSpace({Property(f)})) yield return new ValidationResult(\"El texto no puede estar vacío.\", new[] {{ \"{f.Name}\" }});");
        model.AppendLine("        yield break;\n    }\n}");
        var controller=new StringBuilder("using Microsoft.AspNetCore.Mvc;\nusing Microsoft.AspNetCore.Authorization;\nusing Microsoft.EntityFrameworkCore;\nusing Generated.Models;\n\nnamespace Generated;\n\n");
        controller.AppendLine($"[ApiController]\n[Route(\"{ast.Route[1..]}\")]\npublic class ResourceController(AppDbContext db) : ControllerBase\n{{");
        if(ast.Operations.Contains("GET"))controller.AppendLine("    [HttpGet]\n    public async Task<IActionResult> List(CancellationToken ct) => Ok(await db.Items.AsNoTracking().OrderBy(x=>x.Id).Take(1000).ToListAsync(ct));\n\n    [HttpGet(\"{id:int:min(1)}\")]\n    public async Task<IActionResult> Get(int id, CancellationToken ct) { var item=await db.Items.FindAsync([id],ct); return item is null ? NotFound() : Ok(item); }");
        var assigns=string.Join(", ",ast.Fields.Where(f=>f.Name!="id").Select(f=>$"{Property(f)} = input.{Property(f)}{(f.Type=="texto"?"!":"!.Value")}"));
        if(ast.Operations.Contains("POST"))controller.AppendLine($$"""
            [Authorize, HttpPost]
            public async Task<IActionResult> Create([FromBody]ResourceInput input, CancellationToken ct)
            {
                var item=new {{ast.Name}} { {{assigns}} };
                db.Items.Add(item); await db.SaveChangesAsync(ct);
                return Created($"{{ast.Route}}/{item.Id}", item);
            }
        """);
        if(ast.Operations.Contains("PUT")){
            controller.AppendLine("    [Authorize, HttpPut(\"{id:int:min(1)}\")]\n    public async Task<IActionResult> Update(int id, [FromBody]ResourceInput input, CancellationToken ct)\n    {\n        var item=await db.Items.FindAsync([id],ct); if(item is null) return NotFound();");
            foreach(var f in ast.Fields.Where(f=>f.Name!="id"))controller.AppendLine($"        item.{Property(f)} = input.{Property(f)}{(f.Type=="texto"?"!":"!.Value")};");
            controller.AppendLine("        await db.SaveChangesAsync(ct); return Ok(item);\n    }");
        }
        if(ast.Operations.Contains("DELETE"))controller.AppendLine("    [Authorize, HttpDelete(\"{id:int:min(1)}\")]\n    public async Task<IActionResult> Delete(int id, [FromQuery]bool confirm, CancellationToken ct)\n    {\n        if(!confirm) return Problem(statusCode:400,title:\"Confirma la eliminación con ?confirm=true.\");\n        var item=await db.Items.FindAsync([id],ct); if(item is null) return NotFound();\n        db.Items.Remove(item); await db.SaveChangesAsync(ct); return NoContent();\n    }");
        controller.AppendLine("}");
        return new(){[ast.Name+".cs"]=model.ToString(),[ast.Name+"Controller.cs"]=controller.ToString(),["AppDbContext.cs"]=Template("AppDbContext.cs"),["Program.cs"]=Template("Program.cs"),["Generated.csproj"]=Template("Generated.csproj"),["ApiKeySecurity.cs"]=File.ReadAllText(Path.Combine(env.ContentRootPath,"Infrastructure","ApiKeySecurity.cs")),["DatabaseHealth.cs"]=File.ReadAllText(Path.Combine(env.ContentRootPath,"Infrastructure","DatabaseHealth.cs")),["README.md"]=$"# API {ast.Name}\n\nRequiere .NET 10 y SQL Server.\nConfigura las variables ConnectionStrings__Sql y WriteKey (mínimo 32 caracteres).\nEjecuta dotnet restore y dotnet run. Las migraciones incluidas se aplican al iniciar.\nSwagger: /swagger. CRUD: {ast.Route}.\nEscrituras: cabecera X-Api-Key. Eliminación: ?confirm=true.\nSe rechazan campos desconocidos, tipos incorrectos y valores fuera del modelo.\nGET lista hasta 1000 registros.\n"};
    }
}

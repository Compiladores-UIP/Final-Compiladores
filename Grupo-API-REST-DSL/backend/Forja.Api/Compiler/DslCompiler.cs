using System.Text.Json;
using System.Text.RegularExpressions;

namespace Forja.Api.Compiler;

public class DslException(string message) : Exception(message);
public record Token(string Value, string Kind, int Line, int Column);
public record Field(string Name, string Type);
public record Endpoint(string Method, string Path);
public record ResourceAst(string Name, List<Field> Fields, List<string> Operations, string Route);
public record CompilerResult(List<Token> Tokens, ResourceAst Ast, Dictionary<string,string> Files);

public static class DslCompiler
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> Types = ["entero", "texto", "decimal", "booleano", "fecha"];
    private static readonly HashSet<string> Methods = ["GET", "POST", "PUT", "DELETE"];
    private static readonly HashSet<string> Reserved = new(("abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while record required file scoped var dynamic async await yield partial global init get set value RECURSO OPERACIONES GET POST PUT DELETE").Split(' '), StringComparer.OrdinalIgnoreCase);
    public static List<Token> Lex(string source)
    {
        if (string.IsNullOrWhiteSpace(source) || source.Length > 24000) throw new DslException("El programa debe contener entre 1 y 24000 caracteres.");
        List<Token> tokens = []; int i=0, line=1, column=1;
        while (i<source.Length)
        {
            char c=source[i];
            if(char.IsWhiteSpace(c)) { i++; if(c=='\n'){line++;column=1;}else column++; continue; }
            if(c=='/' && i+1<source.Length && source[i+1]=='/') {while(i<source.Length && source[i]!='\n'){i++;column++;}continue;}
            int start=i, col=column;
            if(char.IsAsciiLetter(c) || c=='_') {while(i<source.Length && (char.IsAsciiLetterOrDigit(source[i]) || source[i]=='_')){i++;column++;}}
            else if("{}:".Contains(c)){i++;column++;}
            else throw new DslException($"Línea {line}, columna {column}: carácter inesperado «{c}».");
            string value=source[start..i];
            tokens.Add(new(value, Methods.Contains(value)||value is "RECURSO" or "OPERACIONES" ? "PALABRA_RESERVADA" : "{}:".Contains(value) ? "SÍMBOLO" : Types.Contains(value)?"TIPO":"IDENTIFICADOR",line,col));
        }
        return tokens;
    }
    public static string Plural(string name)
    {
        var lower=name.ToLowerInvariant();
        return lower.EndsWith('s') ? lower : lower.EndsWith('z') ? lower[..^1]+"ces" : "aeiou".Contains(lower[^1]) ? lower+"s" : lower+"es";
    }
    public static void ValidateResourceName(string name)
    {
        if (name == null || !Regex.IsMatch(name, @"\A[A-Za-z][A-Za-z0-9_]{0,63}\z"))
            throw new DslException("El nombre debe ser un único identificador ASCII de hasta 64 caracteres.");
        var result = Compile($"RECURSO {name} {{ id: entero }} OPERACIONES {{ GET }}");
        if (result.Ast.Name != name)
            throw new DslException("El nombre debe ser un único identificador sin comentarios, espacios ni instrucciones.");
    }
    public static List<Endpoint> Endpoints(ResourceAst ast)
    {
        var endpoints = ast.Operations.Select(op => new Endpoint(op, ast.Route + (op is "PUT" or "DELETE" ? "/{id}" : ""))).ToList();
        if (ast.Operations.Contains("GET")) endpoints.Insert(1, new Endpoint("GET", ast.Route + "/{id}"));
        return endpoints;
    }
    public static CompilerResult Compile(string source)
    {
        var tokens=Lex(source); int pos=0;
        string Take(string? expected=null) {
            var t=pos<tokens.Count?tokens[pos++]:null;
            if(t==null || (expected!=null && t.Value!=expected)) throw new DslException($"Línea {t?.Line ?? tokens.LastOrDefault()?.Line ?? 1}: se esperaba «{expected ?? "identificador"}».");
            return t.Value;
        }
        string Identifier() {
            string n=Take();
            if(!Regex.IsMatch(n,@"^[A-Za-z][A-Za-z0-9_]{0,63}$") || Reserved.Contains(n)) throw new DslException($"Identificador inválido o reservado: «{n}» (máximo 64 caracteres).");
            return n;
        }
        Take("RECURSO"); string name=Identifier();
        if(new[]{"DatabaseHealth","AppDbContext","Program","ApiKeyHandler","ApiKeySecurity","ResourceInput","ResourceController","Migrations","Generated","Forja","String","DateTime","Task","ControllerBase","ApiController","DbContext","DbSet","Int32","Boolean","Object","Key","Required","Precision","Range","StringLength","JsonPropertyName","JsonUnmappedMemberHandling","IValidatableObject","ValidationContext","ValidationResult","IEnumerable","CancellationToken","IActionResult","DbContextOptions","ModelBuilder","ContextFactory","IDesignTimeDbContextFactory","Environment","HttpGet","HttpPost","HttpPut","HttpDelete","Route","Authorize","DatabaseGenerated","DatabaseGeneratedOption","JsonUnmappedMemberHandlingAttribute"}.Contains(name,StringComparer.OrdinalIgnoreCase)) throw new DslException($"Nombre de recurso reservado por el generador: {name}.");
        Take("{"); List<Field> fields=[];
        while(pos<tokens.Count && tokens[pos].Value!="}") {
            var field=Identifier();Take(":");var type=Take();
            if(!Types.Contains(type)) throw new DslException($"Tipo «{type}» no válido para {field}.");
            if(fields.Any(f=>f.Name.Equals(field,StringComparison.OrdinalIgnoreCase))) throw new DslException($"Campo duplicado: {field}.");
            if(field.Equals(name,StringComparison.OrdinalIgnoreCase) || field.Equals("ResourceInput",StringComparison.OrdinalIgnoreCase) || field.Equals("Validate",StringComparison.OrdinalIgnoreCase)) throw new DslException($"El campo {field} coincide con un nombre reservado del modelo C#.");
            fields.Add(new(field,type));
            if(fields.Count>40)throw new DslException("Máximo 40 campos por recurso.");
        }
        Take("}");Take("OPERACIONES");Take("{"); List<string> operations=[];
        while(pos<tokens.Count && tokens[pos].Value!="}") {var op=Take();if(!Methods.Contains(op))throw new DslException($"Operación no válida: {op}.");if(operations.Contains(op))throw new DslException($"Endpoint duplicado: {op}.");operations.Add(op);}
        Take("}");if(pos!=tokens.Count)throw new DslException("Contenido inesperado al final del programa.");
        if(!fields.Any(f=>f.Name=="id" && f.Type=="entero"))throw new DslException("El recurso requiere un campo id: entero.");
        if(operations.Count==0)throw new DslException("Define al menos una operación HTTP.");
        return new(tokens,new(name,fields,operations,"/api/"+Plural(name)),[]);
    }
}

using Forja.Api.Compiler;

namespace Forja.Tests;

public class CompilerTests
{
    const string Valid="// Fuente\nRECURSO Producto { id: entero nombre: texto precio: decimal activo: booleano creado: fecha } OPERACIONES { GET POST PUT DELETE }";
    [Fact] public void ProducesTokensAndTypedAst(){var r=DslCompiler.Compile(Valid);Assert.Equal("Producto",r.Ast.Name);Assert.Equal("/api/productos",r.Ast.Route);Assert.Equal(5,r.Ast.Fields.Count);Assert.Equal(4,r.Ast.Operations.Count);Assert.Equal(2,r.Tokens[0].Line);Assert.Equal(1,r.Tokens[0].Column);}
    [Theory]
    [InlineData("nombre: texto","nombre: moneda","Tipo")]
    [InlineData("precio: decimal","nombre: decimal","duplicado")]
    [InlineData("GET POST","GET GET","duplicado")]
    [InlineData("id: entero","id entero","esperaba")]
    [InlineData("id: entero","id: texto","id: entero")]
    [InlineData("nombre: texto","producto: texto","reservado")]
    [InlineData("nombre: texto","Validate: texto","reservado")]
    [InlineData("nombre: texto","ResourceInput: texto","reservado")]
    public void RejectsInvalidPrograms(string from,string to,string message)=>Assert.Contains(message,Assert.Throws<DslException>(()=>DslCompiler.Compile(Valid.Replace(from,to))).Message);
    [Fact] public void RejectsTrailingContent()=>Assert.Throws<DslException>(()=>DslCompiler.Compile(Valid+" otraCosa"));
    [Fact] public void RejectsUnexpectedCharactersWithLocation(){var error=Assert.Throws<DslException>(()=>DslCompiler.Compile("\n@"));Assert.Contains("Línea 2, columna 1",error.Message);}
    [Fact] public void RejectsReservedClassNames()=>Assert.Throws<DslException>(()=>DslCompiler.Compile(Valid.Replace("Producto","AppDbContext")));
    [Fact] public void RejectsCodeInjection()=>Assert.Throws<DslException>(()=>DslCompiler.Compile(Valid.Replace("Producto","Producto;System")));
    [Fact] public void RejectsEmptyOperations()=>Assert.Throws<DslException>(()=>DslCompiler.Compile(Valid.Replace("GET POST PUT DELETE","")));
    [Theory][InlineData("Producto","productos")][InlineData("Cliente","clientes")][InlineData("Red","redes")][InlineData("Luz","luces")][InlineData("Redes","redes")]
    public void UsesDeterministicRoutes(string name,string plural)=>Assert.Equal(plural,DslCompiler.Plural(name));
    [Theory]
    [InlineData("Control { id: entero } OPERACIONES { GET }//")]
    [InlineData("Producto // comentario")]
    [InlineData("Producto ")]
    [InlineData("Producto\n")]
    [InlineData("9Producto")]
    [InlineData("DatabaseHealth")]
    [InlineData("AppDbContext")]
    public void RejectsInvalidDefinitionNames(string name)=>Assert.Throws<DslException>(()=>DslCompiler.ValidateResourceName(name));
    [Fact] public void AcceptsExactDefinitionName()=>DslCompiler.ValidateResourceName("Pedido_Detalle2");
    [Fact] public void DescribesEveryGeneratedBusinessEndpoint(){var r=DslCompiler.Compile(Valid);var endpoints=DslCompiler.Endpoints(r.Ast);Assert.Equal(5,endpoints.Count);Assert.Contains(endpoints,e=>e.Method=="GET" && e.Path=="/api/productos/{id}");Assert.Equal(endpoints.Count,endpoints.Distinct().Count());}
}

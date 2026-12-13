using CompiladorEsquemasBD.Core.AST;
using CompiladorEsquemasBD.Core.Errores;
using CompiladorEsquemasBD.Core.Lexico;
using CompiladorEsquemasBD.Core.Sintactico;

namespace CompiladorEsquemasBD.Tests;

/// <summary>Pruebas de la fase 2: análisis sintáctico y construcción del AST.</summary>
public class AnalizadorSintacticoTests
{
    private static (ProgramaNodo Ast, ListaDiagnosticos Diagnosticos) Analizar(string fuente)
    {
        var diagnosticos = new ListaDiagnosticos();
        var tokens = new AnalizadorLexico(fuente, diagnosticos).Analizar();
        var ast = new AnalizadorSintactico(tokens, diagnosticos).Analizar();
        return (ast, diagnosticos);
    }

    [Fact]
    public void ConstruyeElAstDeUnProgramaCompleto()
    {
        var (ast, diag) = Analizar(Utilidades.ProgramaBase);

        Assert.Empty(diag.Items);
        Assert.Equal("Tienda", ast.BaseDatos!.Nombre);
        Assert.Equal(2, ast.BaseDatos.Opciones.Count);
        Assert.Equal(new[] { "Categoria", "Producto" }, ast.Tablas.Select(t => t.Nombre));
        Assert.Equal(5, ast.Tablas[1].Columnas.Count);
        Assert.Equal("IX_Producto_Nombre", Assert.Single(ast.Indices).Nombre);
    }

    [Fact]
    public void ReconoceTiposConParametros()
    {
        var (ast, diag) = Analizar("TABLA A { Id: ENTERO PK\n Nombre: TEXTO(80)\n Precio: DECIMAL(10, 2) }");

        Assert.Empty(diag.Items);
        var columnas = ast.Tablas[0].Columnas;
        Assert.Equal(new[] { 80m }, columnas[1].Tipo.Parametros);
        Assert.Equal(new[] { 10m, 2m }, columnas[2].Tipo.Parametros);
    }

    [Fact]
    public void ReconoceLlaveForaneaConTablaColumnaYAcciones()
    {
        var (ast, diag) = Analizar("TABLA A { Id: ENTERO PK\n RolId: ENTERO FK(Rol.Codigo) EN_BORRAR CASCADA EN_ACTUALIZAR NULO }");

        Assert.Empty(diag.Items);
        var columna = ast.Tablas[0].Columnas[1];
        var fk = columna.Obtener(TipoRestriccion.Fk)!;
        Assert.Equal("Rol", fk.TablaReferenciada);
        Assert.Equal("Codigo", fk.ColumnaReferenciada);
        Assert.Equal(AccionReferencial.Cascada, columna.Obtener(TipoRestriccion.EnBorrar)!.Accion);
        Assert.Equal(AccionReferencial.Nulo, columna.Obtener(TipoRestriccion.EnActualizar)!.Accion);
    }

    [Fact]
    public void FkSinDestinoSeDejaParaInferir()
    {
        var (ast, diag) = Analizar("TABLA Usuario { Id: ENTERO PK\n RolId: ENTERO FK }");

        Assert.Empty(diag.Items);
        Assert.Null(ast.Tablas[0].Columnas[1].Obtener(TipoRestriccion.Fk)!.TablaReferenciada);
    }

    [Fact]
    public void ReconoceLasTresFormasDeVerificar()
    {
        var (ast, diag) = Analizar("TABLA A {\n Id: ENTERO PK\n Edad: ENTERO VERIFICAR(>= 18)\n Nota: ENTERO VERIFICAR(ENTRE 0 Y 100)\n Estado: TEXTO(10) VERIFICAR(EN (\"A\", \"B\"))\n}");

        Assert.Empty(diag.Items);
        var c = ast.Tablas[0].Columnas;
        Assert.Equal(">= 18", c[1].Obtener(TipoRestriccion.Verificar)!.Condicion!.Texto);
        Assert.Equal(TipoCondicion.Entre, c[2].Obtener(TipoRestriccion.Verificar)!.Condicion!.Tipo);
        Assert.Equal(2, c[3].Obtener(TipoRestriccion.Verificar)!.Condicion!.Valores.Count);
    }

    [Fact]
    public void ReconoceRestriccionesDeTablaPkYUnicoCompuestos()
    {
        var (ast, diag) = Analizar("TABLA M {\n A: ENTERO\n B: ENTERO\n PK(A, B)\n UNICO(B, A)\n}");

        Assert.Empty(diag.Items);
        var tabla = ast.Tablas[0];
        Assert.Equal(2, tabla.Columnas.Count);
        Assert.True(tabla.Restricciones[0].EsPk);
        Assert.False(tabla.Restricciones[1].EsPk);
        Assert.Equal(new[] { "A", "B" }, tabla.Restricciones[0].Columnas.Select(c => c.Nombre));
    }

    [Fact]
    public void ReconoceIndicesUnicos()
    {
        var (ast, diag) = Analizar("INDICE IX_Correo EN Usuario(Correo, Nombre) UNICO");

        Assert.Empty(diag.Items);
        var indice = Assert.Single(ast.Indices);
        Assert.True(indice.Unico);
        Assert.Equal("Usuario", indice.Tabla);
    }

    [Fact]
    public void FaltaDosPuntosReportaSin001YRecuperaLaSiguienteColumna()
    {
        var (ast, diag) = Analizar("TABLA A {\n Id: ENTERO\n Nombre TEXTO\n Precio: DECIMAL\n}");

        Assert.Contains(CatalogoErrores.TokenInesperado, diag.Select(d => d.Codigo));
        Assert.Equal(new[] { "Id", "Precio" }, ast.Tablas[0].Columnas.Select(c => c.Nombre));
    }

    [Fact]
    public void FaltaLlaveDeCierreReportaSin003()
    {
        var (ast, diag) = Analizar("TABLA A {\n Id: ENTERO\nTABLA B { Id: ENTERO }");

        Assert.Contains(CatalogoErrores.BloqueSinCerrar, diag.Select(d => d.Codigo));
        Assert.Equal(2, ast.Tablas.Count);
    }

    [Theory]
    [InlineData("UNIQUE", "UNICO")]
    [InlineData("DEFAULT", "DEFECTO")]
    [InlineData("no_nulo", "NO_NULO")]
    public void RestriccionMalEscritaSugiereLaCorrecta(string escrita, string sugerida)
    {
        var (_, diag) = Analizar($"TABLA A {{\n Id: ENTERO PK\n Nombre: TEXTO {escrita}\n}}");

        var error = Assert.Single(diag.Items);
        Assert.Equal(CatalogoErrores.RestriccionDesconocida, error.Codigo);
        Assert.Contains(sugerida, error.Sugerencia);
    }

    [Fact]
    public void AccionReferencialInvalidaReportaSin011()
    {
        var (_, diag) = Analizar("TABLA A { Id: ENTERO PK\n BId: ENTERO FK(B) EN_BORRAR BORRAR }");

        Assert.Contains(CatalogoErrores.AccionReferencialNoValida, diag.Select(d => d.Codigo));
    }

    [Fact]
    public void DefectoSinValorReportaSin008()
    {
        var (_, diag) = Analizar("TABLA A { Id: ENTERO PK\n Precio: DECIMAL DEFECTO }");

        Assert.Contains(CatalogoErrores.ValorNoValido, diag.Select(d => d.Codigo));
    }

    [Fact]
    public void VerificarMalFormadoReportaSin009()
    {
        var (_, diag) = Analizar("TABLA A { Id: ENTERO PK\n Edad: ENTERO VERIFICAR(18) }");

        Assert.Contains(CatalogoErrores.CondicionNoValida, diag.Select(d => d.Codigo));
    }

    [Fact]
    public void PalabraReservadaComoNombreReportaSin010()
    {
        var (_, diag) = Analizar("TABLA A {\n Id: ENTERO\n EN: ENTERO\n}");

        Assert.Contains(CatalogoErrores.PalabraReservadaComoNombre, diag.Select(d => d.Codigo));
    }

    [Fact]
    public void PalabraReservadaEnMinusculaSugiereMayusculas()
    {
        var error = Analizar("tabla A { Id: ENTERO }").Diagnosticos.First();

        Assert.Equal(CatalogoErrores.InstruccionNoValida, error.Codigo);
        Assert.Contains("TABLA", error.Sugerencia);
    }

    [Fact]
    public void BaseDatosDespuesDeUnaTablaReportaSin005()
    {
        var (_, diag) = Analizar("TABLA A { Id: ENTERO }\nBASEDATOS Demo");

        Assert.Contains(CatalogoErrores.BaseDatosDuplicadaOFueraDeLugar, diag.Select(d => d.Codigo));
    }

    [Fact]
    public void OpcionDeBaseDatosDesconocidaReportaSin007()
    {
        var (_, diag) = Analizar("BASEDATOS Demo { PUERTO \"1433\" }");

        Assert.Contains(CatalogoErrores.OpcionBdDesconocida, diag.Select(d => d.Codigo));
    }

    [Fact]
    public void LaRecuperacionPermiteReportarVariosErroresEnUnaCompilacion()
    {
        var (ast, diag) = Analizar("TABLA A {\n Id ENTERO\n}\nTABLA B {\n X: \n}\nTABLA C { Id: ENTERO }");

        Assert.True(diag.CantidadErrores >= 2);
        Assert.Contains(ast.Tablas, t => t.Nombre == "C");
    }

    [Fact]
    public void ElImpresorDelAstMuestraLaJerarquia()
    {
        var (ast, _) = Analizar("TABLA A { Id: ENTERO PK }");

        var texto = ImpresorAst.Imprimir(ast);
        Assert.Contains("Tabla: A", texto);
        Assert.Contains("└── Restricción: PK", texto);
    }
}

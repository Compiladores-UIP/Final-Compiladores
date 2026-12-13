using CompiladorEsquemasBD.Core.Errores;
using CompiladorEsquemasBD.Core.Lexico;

namespace CompiladorEsquemasBD.Tests;

/// <summary>Pruebas de la fase 1: análisis léxico.</summary>
public class AnalizadorLexicoTests
{
    private static (IReadOnlyList<Token> Tokens, ListaDiagnosticos Diagnosticos) Analizar(string fuente)
    {
        var diagnosticos = new ListaDiagnosticos();
        var tokens = new AnalizadorLexico(fuente, diagnosticos).Analizar();
        return (tokens, diagnosticos);
    }

    [Fact]
    public void ReconocePalabrasReservadasTiposIdentificadoresYSimbolos()
    {
        var (tokens, diag) = Analizar("TABLA Usuario { Id: ENTERO PK }");

        Assert.Equal(new[]
        {
            TokenTipo.Tabla, TokenTipo.Identificador, TokenTipo.LlaveAbre, TokenTipo.Identificador,
            TokenTipo.DosPuntos, TokenTipo.TipoDato, TokenTipo.Pk, TokenTipo.LlaveCierra, TokenTipo.FinArchivo
        }, tokens.Select(t => t.Tipo));
        Assert.Empty(diag.Items);
    }

    [Fact]
    public void ReconoceOperadoresDeComparacion()
    {
        var (tokens, diag) = Analizar("> >= < <= = <> !=");

        Assert.Equal(new[]
        {
            TokenTipo.Mayor, TokenTipo.MayorIgual, TokenTipo.Menor, TokenTipo.MenorIgual,
            TokenTipo.Igual, TokenTipo.Distinto, TokenTipo.Distinto, TokenTipo.FinArchivo
        }, tokens.Select(t => t.Tipo));
        Assert.Empty(diag.Items);
    }

    [Fact]
    public void ReconoceReferenciaTablaPuntoColumna()
    {
        var (tokens, _) = Analizar("FK(Rol.Id)");

        Assert.Equal(new[]
        {
            TokenTipo.Fk, TokenTipo.ParenAbre, TokenTipo.Identificador, TokenTipo.Punto,
            TokenTipo.Identificador, TokenTipo.ParenCierra, TokenTipo.FinArchivo
        }, tokens.Select(t => t.Tipo));
    }

    [Fact]
    public void RegistraLineaYColumnaDeCadaToken()
    {
        var (tokens, _) = Analizar("TABLA A {\n    Id: ENTERO\n}");

        var id = tokens.First(t => t.Lexema == "Id");
        Assert.Equal(2, id.Linea);
        Assert.Equal(5, id.Columna);
        Assert.Equal(3, tokens.First(t => t.Tipo == TokenTipo.LlaveCierra).Linea);
    }

    [Fact]
    public void IgnoraComentariosDeLineaYDeBloque()
    {
        var (tokens, diag) = Analizar("// comentario\n/* bloque\n de varias líneas */ TABLA X {}");

        Assert.Equal(TokenTipo.Tabla, tokens[0].Tipo);
        Assert.Equal(3, tokens[0].Linea);
        Assert.Empty(diag.Items);
    }

    [Theory]
    [InlineData("100", 100)]
    [InlineData("10.5", 10.5)]
    [InlineData("-3", -3)]
    [InlineData("0.01", 0.01)]
    public void ReconoceNumerosEnterosDecimalesYNegativos(string lexema, double esperado)
    {
        var (tokens, diag) = Analizar(lexema);

        Assert.Equal(TokenTipo.Numero, tokens[0].Tipo);
        Assert.Equal((decimal)esperado, (decimal)tokens[0].Valor!);
        Assert.Empty(diag.Items);
    }

    [Fact]
    public void ReconoceCadenasConSecuenciasDeEscape()
    {
        var (tokens, diag) = Analizar("\"hola \\\"mundo\\\"\"");

        Assert.Equal(TokenTipo.Cadena, tokens[0].Tipo);
        Assert.Equal("hola \"mundo\"", tokens[0].Valor);
        Assert.Empty(diag.Items);
    }

    [Fact]
    public void LasPalabrasReservadasDistinguenMayusculas()
    {
        var (tokens, _) = Analizar("tabla TABLA Texto TEXTO NO_NULO");

        Assert.Equal(TokenTipo.Identificador, tokens[0].Tipo);
        Assert.Equal(TokenTipo.Tabla, tokens[1].Tipo);
        Assert.Equal(TokenTipo.Identificador, tokens[2].Tipo);
        Assert.Equal(TokenTipo.TipoDato, tokens[3].Tipo);
        Assert.Equal(TokenTipo.NoNulo, tokens[4].Tipo);
    }

    [Theory]
    [InlineData("Id: ENTERO PK;", CatalogoErrores.CaracterNoValido)]
    [InlineData("Nombre: TEXTO @", CatalogoErrores.CaracterNoValido)]
    [InlineData("DESCRIPCION \"Ventas", CatalogoErrores.CadenaSinCerrar)]
    [InlineData("/* sin cerrar", CatalogoErrores.ComentarioSinCerrar)]
    [InlineData("DEFECTO 12.", CatalogoErrores.NumeroMalFormado)]
    [InlineData("TEXTO(12abc)", CatalogoErrores.NumeroMalFormado)]
    [InlineData("\"tab \\q\"", CatalogoErrores.EscapeNoValido)]
    [InlineData("Año: ENTERO", CatalogoErrores.IdentificadorNoAscii)]
    public void DetectaErroresLexicos(string fuente, string codigoEsperado)
    {
        var (_, diag) = Analizar(fuente);

        Assert.Contains(codigoEsperado, diag.Select(d => d.Codigo));
        Assert.All(diag, d => Assert.Equal(FaseCompilacion.Lexico, d.Fase));
    }

    [Fact]
    public void ContinuaDespuesDeUnErrorYReportaVarios()
    {
        var (tokens, diag) = Analizar("Id: ENTERO; Nombre: TEXTO @ Precio: DECIMAL #");

        Assert.Equal(3, diag.CantidadErrores);
        Assert.Contains(tokens, t => t.Lexema == "Precio");
    }

    [Fact]
    public void SiempreTerminaEnFinDeArchivo()
    {
        var (tokens, _) = Analizar("");

        Assert.Single(tokens);
        Assert.Equal(TokenTipo.FinArchivo, tokens[0].Tipo);
    }
}

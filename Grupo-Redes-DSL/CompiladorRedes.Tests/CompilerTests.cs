using System.Text.Json;
using CompiladorRedes.Core;
using Xunit;

namespace CompiladorRedes.Tests;

public class CompilerTests
{
    private const string Valid =
        "EQUIPO R1 {\n  PUERTO G0/0 IP 192.168.10.1/24\n  CAMINO 0.0.0.0/0 VIA 192.168.10.254\n}";

    // Envuelve instrucciones en un dispositivo. La primera instrucción queda en la línea 2.
    private static string Dev(params string[] lines) => "EQUIPO R1 {\n" + string.Join("\n", lines) + "\n}";

    // ---------- Léxico ----------

    [Fact]
    public void Lexer_Tokeniza_El_Ejemplo_De_La_Guia()
    {
        var (tokens, errors) = Lexer.Tokenize(Valid);
        Assert.Empty(errors);
        Assert.Equal(13, tokens.Count);
        Assert.Equal(TokenType.Dispositivo, tokens[0].Type);
        Assert.Equal(TokenType.Identificador, tokens[1].Type);
        Assert.Equal(TokenType.LlaveAbre, tokens[2].Type);
        Assert.Equal(TokenType.DireccionCidr, tokens[6].Type);
        Assert.Equal(TokenType.FinArchivo, tokens[^1].Type);
    }

    [Fact]
    public void Lexer_Ignora_Comentarios_Y_Acepta_Minusculas()
    {
        var (tokens, errors) = Lexer.Tokenize("# comentario\nequipo R1 { }");
        Assert.Empty(errors);
        Assert.Equal(TokenType.Dispositivo, tokens[0].Type);
        Assert.Equal(2, tokens[0].Line);
    }

    [Fact]
    public void Lexer_Reporta_Caracter_No_Permitido()
    {
        var (_, errors) = Lexer.Tokenize("EQUIPO R1 { @ }");
        var e = Assert.Single(errors);
        Assert.Equal(CompilePhase.Lexico, e.Phase);
        Assert.Equal(1, e.Line);
    }

    [Fact]
    public void Lexer_Reporta_Cadena_Sin_Cerrar()
    {
        var (_, errors) = Lexer.Tokenize("EQUIPO R1 {\n PUERTO G0/0 IP 10.0.0.1/24 DESCRIPCION \"hola\n}");
        Assert.Contains(errors, e => e.Phase == CompilePhase.Lexico && e.Line == 2);
    }

    // ---------- Sintaxis y AST ----------

    [Fact]
    public void Parser_Construye_El_Arbol()
    {
        var r = NetworkCompiler.Compile(Valid);
        Assert.NotNull(r.Ast);
        var d = Assert.Single(r.Ast!.Devices);
        Assert.Equal("R1", d.Name);
        var i = Assert.Single(d.Interfaces);
        Assert.Equal("G0/0", i.Name);
        Assert.Equal(24, i.Prefix);
        var route = Assert.Single(d.Routes);
        Assert.Equal("192.168.10.254", route.NextHop);
    }

    [Fact]
    public void Parser_Reporta_Llave_Sin_Cerrar()
    {
        var r = NetworkCompiler.Compile("EQUIPO R1 {\n PUERTO G0/0 IP 10.0.0.1/24");
        var e = Assert.Single(r.Errors);
        Assert.Equal(CompilePhase.Sintactico, e.Phase);
        Assert.Contains("Falta", e.Message);
    }

    [Fact]
    public void Parser_Reporta_Instruccion_Invalida()
    {
        var r = NetworkCompiler.Compile(Dev("HOLA MUNDO"));
        var e = Assert.Single(r.Errors);
        Assert.Equal(CompilePhase.Sintactico, e.Phase);
        Assert.Equal(2, e.Line);
    }

    [Fact]
    public void Parser_Reporta_Falta_De_Palabra_IP()
    {
        var r = NetworkCompiler.Compile(Dev("PUERTO G0/0 192.168.1.1/24"));
        Assert.Contains(r.Errors, e => e.Phase == CompilePhase.Sintactico && e.Message.Contains("IP"));
    }

    [Fact]
    public void Parser_Rechaza_Programa_Vacio()
    {
        var r = NetworkCompiler.Compile("   # nada\n");
        Assert.Contains(r.Errors, e => e.Phase == CompilePhase.Sintactico);
    }

    // ---------- Semántica ----------

    [Theory]
    [InlineData("192.168.10.300/24")]
    [InlineData("192.168.10/24")]
    [InlineData("10.0.0.256/8")]
    public void Semantica_Rechaza_Ip_Invalida(string address)
    {
        var r = NetworkCompiler.Compile(Dev($"PUERTO G0/0 IP {address}"));
        Assert.Contains(r.Errors, e => e.Phase == CompilePhase.Semantico && e.Line == 2);
    }

    [Fact]
    public void Semantica_Rechaza_Direccion_De_Red()
    {
        var r = NetworkCompiler.Compile(Dev("PUERTO G0/0 IP 192.168.10.0/24"));
        Assert.Contains(r.Errors, e => e.Message.Contains("dirección de red"));
    }

    [Fact]
    public void Semantica_Rechaza_Broadcast()
    {
        var r = NetworkCompiler.Compile(Dev("PUERTO G0/0 IP 192.168.10.255/24"));
        Assert.Contains(r.Errors, e => e.Message.Contains("broadcast"));
    }

    [Fact]
    public void Semantica_Rechaza_Prefijo_Invalido()
    {
        var r = NetworkCompiler.Compile(Dev("PUERTO G0/0 IP 192.168.10.1/40"));
        Assert.Contains(r.Errors, e => e.Message.Contains("prefijo"));
    }

    [Fact]
    public void Semantica_Rechaza_Interfaz_Duplicada()
    {
        var r = NetworkCompiler.Compile(Dev("PUERTO G0/0 IP 10.0.0.1/24", "PUERTO g0/0 IP 10.0.1.1/24"));
        Assert.Contains(r.Errors, e => e.Line == 3 && e.Message.Contains("ya fue definida"));
    }

    [Fact]
    public void Semantica_Rechaza_Subredes_Solapadas()
    {
        var r = NetworkCompiler.Compile(Dev("PUERTO G0/0 IP 192.168.10.1/24", "PUERTO G0/1 IP 192.168.10.129/25"));
        Assert.Contains(r.Errors, e => e.Line == 3 && e.Message.Contains("solapa"));
    }

    [Fact]
    public void Semantica_Rechaza_Gateway_No_Alcanzable()
    {
        var r = NetworkCompiler.Compile(Dev("PUERTO G0/0 IP 192.168.10.1/24", "CAMINO 0.0.0.0/0 VIA 10.9.9.9"));
        Assert.Contains(r.Errors, e => e.Line == 3 && e.Message.Contains("alcanzable"));
    }

    [Fact]
    public void Semantica_Rechaza_Red_Destino_Que_No_Es_Red()
    {
        var r = NetworkCompiler.Compile(Dev("PUERTO G0/0 IP 192.168.10.1/24", "CAMINO 10.0.0.5/24 VIA 192.168.10.254"));
        Assert.Contains(r.Errors, e => e.Line == 3 && e.Message.Contains("no es una dirección de red"));
    }

    [Fact]
    public void Semantica_Rechaza_Dispositivo_Duplicado()
    {
        var r = NetworkCompiler.Compile("EQUIPO R1 { }\nEQUIPO r1 { }");
        Assert.Contains(r.Errors, e => e.Line == 2 && e.Message.Contains("duplicado"));
    }

    [Fact]
    public void Semantica_Reporta_Varios_Errores_Con_Su_Linea()
    {
        var r = NetworkCompiler.Compile(Dev("PUERTO G0/0 IP 192.168.10.300/24", "PUERTO G0/0 IP 10.0.0.1/24"));
        Assert.True(r.Errors.Count >= 2);
        Assert.Equal(r.Errors.OrderBy(e => e.Line).ToList(), r.Errors);
    }

    // ---------- Generación ----------

    [Fact]
    public void Generador_Produce_La_Salida_Esperada_De_La_Guia()
    {
        var r = NetworkCompiler.Compile(Valid);
        Assert.True(r.Success);
        var expected =
            "! ---- R1 ----\n" +
            "hostname R1\n" +
            "interface g0/0\n" +
            " ip address 192.168.10.1 255.255.255.0\n" +
            " no shutdown\n" +
            "ip route 0.0.0.0 0.0.0.0 192.168.10.254";
        Assert.Equal(expected, r.CiscoConfig);
    }

    [Fact]
    public void Generador_Soporta_Descripcion_Y_Apagada()
    {
        var r = NetworkCompiler.Compile(Dev("PUERTO G0/1 IP 10.0.0.1/30 DESCRIPCION \"Enlace a ISP\" APAGADA"));
        Assert.True(r.Success);
        Assert.Contains(" description Enlace a ISP", r.CiscoConfig);
        Assert.Contains(" ip address 10.0.0.1 255.255.255.252", r.CiscoConfig);
        Assert.Contains(" shutdown", r.CiscoConfig);
        Assert.DoesNotContain("no shutdown", r.CiscoConfig);
    }

    [Fact]
    public void Generador_Soporta_Varios_Dispositivos()
    {
        var r = NetworkCompiler.Compile("EQUIPO R1 { PUERTO G0/0 IP 10.0.0.1/24 }\nEQUIPO R2 { PUERTO G0/0 IP 10.0.1.1/24 }");
        Assert.True(r.Success);
        Assert.Contains("hostname R1", r.CiscoConfig);
        Assert.Contains("hostname R2", r.CiscoConfig);
    }

    [Fact]
    public void Generador_Json_Es_Valido()
    {
        var r = NetworkCompiler.Compile(Valid);
        using var doc = JsonDocument.Parse(r.JsonConfig);
        var first = doc.RootElement[0];
        Assert.Equal("R1", first.GetProperty("hostname").GetString());
        Assert.Equal("255.255.255.0", first.GetProperty("interfaces")[0].GetProperty("mask").GetString());
    }

    [Fact]
    public void Si_Hay_Errores_No_Se_Genera_Salida()
    {
        var r = NetworkCompiler.Compile(Dev("PUERTO G0/0 IP 192.168.10.300/24"));
        Assert.False(r.Success);
        Assert.Equal("", r.CiscoConfig);
    }
}

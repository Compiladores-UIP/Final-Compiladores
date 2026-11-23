namespace CompiladorRedes.Core;

public sealed record ParseResult(ProgramNode? Program, CompileError? Error);

/// <summary>
/// Fase 2: parser de descenso recursivo.
/// Gramática (EBNF):
///   programa    = dispositivo { dispositivo } ;
///   dispositivo = "EQUIPO" IDENT "{" { interfaz | ruta } "}" ;
///   interfaz    = "PUERTO" IDENT "IP" CIDR [ "DESCRIPCION" CADENA ] [ "APAGADA" ] ;
///   ruta        = "CAMINO" CIDR "VIA" IP ;
/// </summary>
public sealed class Parser
{
    private sealed class SyntaxException : Exception
    {
        public int Line { get; }
        public SyntaxException(int line, string message) : base(message) { Line = line; }
    }

    private readonly IReadOnlyList<Token> _tokens;
    private int _pos;

    public Parser(IReadOnlyList<Token> tokens) { _tokens = tokens; }

    private Token Peek => _tokens[_pos];

    private Token Next()
    {
        var t = _tokens[_pos];
        if (t.Type != TokenType.FinArchivo) _pos++;
        return t;
    }

    private bool Match(TokenType type)
    {
        if (Peek.Type != type) return false;
        Next();
        return true;
    }

    private static string Describe(Token t) =>
        t.Type == TokenType.FinArchivo ? "el final del texto" : $"“{t.Lexeme}”";

    private Token Expect(TokenType type, string expected)
    {
        if (Peek.Type != type)
            throw new SyntaxException(Peek.Line, $"Se esperaba {expected} y se encontró {Describe(Peek)}");
        return Next();
    }

    public ParseResult Parse()
    {
        var program = new ProgramNode();
        try
        {
            while (Peek.Type != TokenType.FinArchivo)
                program.Devices.Add(ParseDevice());

            if (program.Devices.Count == 0)
                throw new SyntaxException(Peek.Line, "El programa está vacío: defina al menos un EQUIPO");

            return new ParseResult(program, null);
        }
        catch (SyntaxException ex)
        {
            return new ParseResult(null, new CompileError(CompilePhase.Sintactico, ex.Line, ex.Message));
        }
    }

    private DeviceNode ParseDevice()
    {
        var kw = Expect(TokenType.Dispositivo, "la palabra EQUIPO");
        var name = Expect(TokenType.Identificador, "el nombre del dispositivo");
        Expect(TokenType.LlaveAbre, "“{”");

        var device = new DeviceNode { Name = name.Lexeme, Line = kw.Line };

        while (Peek.Type != TokenType.LlaveCierra)
        {
            switch (Peek.Type)
            {
                case TokenType.Interfaz: device.Interfaces.Add(ParseInterface()); break;
                case TokenType.Ruta: device.Routes.Add(ParseRoute()); break;
                case TokenType.FinArchivo:
                    throw new SyntaxException(Peek.Line, $"Falta “}}” para cerrar el dispositivo {device.Name}");
                default:
                    throw new SyntaxException(Peek.Line,
                        $"Instrucción no válida {Describe(Peek)}: dentro de un dispositivo solo se permite PUERTO o CAMINO");
            }
        }

        Expect(TokenType.LlaveCierra, "“}”");
        return device;
    }

    private InterfaceNode ParseInterface()
    {
        var kw = Expect(TokenType.Interfaz, "la palabra PUERTO");
        var name = Expect(TokenType.Identificador, "el nombre de la interfaz (por ejemplo G0/0)");
        Expect(TokenType.Ip, "la palabra IP");
        var addr = Expect(TokenType.DireccionCidr, "una dirección con prefijo (por ejemplo 192.168.10.1/24)");
        var (address, prefix) = SplitCidr(addr.Lexeme);

        var node = new InterfaceNode { Name = name.Lexeme, Address = address, Prefix = prefix, Line = kw.Line };

        while (true)
        {
            if (Match(TokenType.Descripcion))
                node.Description = Expect(TokenType.Cadena, "un texto entre comillas después de DESCRIPCION").Lexeme;
            else if (Match(TokenType.Apagada))
                node.Shutdown = true;
            else
                break;
        }
        return node;
    }

    private RouteNode ParseRoute()
    {
        var kw = Expect(TokenType.Ruta, "la palabra CAMINO");
        var net = Expect(TokenType.DireccionCidr, "la red destino con prefijo (por ejemplo 0.0.0.0/0)");
        Expect(TokenType.Via, "la palabra VIA");
        var gw = Expect(TokenType.DireccionCidr, "la dirección IP del siguiente salto");
        var (network, prefix) = SplitCidr(net.Lexeme);

        return new RouteNode { Network = network, Prefix = prefix, NextHop = gw.Lexeme, Line = kw.Line };
    }

    private static (string Address, int Prefix) SplitCidr(string text)
    {
        int slash = text.IndexOf('/');
        if (slash < 0) return (text, -1);
        string address = text[..slash];
        return int.TryParse(text[(slash + 1)..], out int prefix) ? (address, prefix) : (address, -1);
    }
}

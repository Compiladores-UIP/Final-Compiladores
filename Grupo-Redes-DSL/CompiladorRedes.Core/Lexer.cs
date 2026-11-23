using System.Text;
using System.Text.RegularExpressions;

namespace CompiladorRedes.Core;

/// <summary>Fase 1: convierte el texto fuente en una lista de tokens.</summary>
public static class Lexer
{
    private static readonly Dictionary<string, TokenType> Keywords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["EQUIPO"] = TokenType.Dispositivo,
        ["PUERTO"] = TokenType.Interfaz,
        ["IP"] = TokenType.Ip,
        ["CAMINO"] = TokenType.Ruta,
        ["VIA"] = TokenType.Via,
        ["DESCRIPCION"] = TokenType.Descripcion,
        ["APAGADA"] = TokenType.Apagada,
    };

    private static readonly Regex AddressShape = new(@"^[0-9.]+(/[0-9]+)?$", RegexOptions.Compiled);

    private static bool IsWordChar(char c) =>
        char.IsLetterOrDigit(c) || c == '.' || c == '/' || c == '_' || c == '-' || c == ':';

    public static (List<Token> Tokens, List<CompileError> Errors) Tokenize(string source)
    {
        var tokens = new List<Token>();
        var errors = new List<CompileError>();
        int i = 0, line = 1, col = 1;

        void Advance()
        {
            if (source[i] == '\n') { line++; col = 1; } else { col++; }
            i++;
        }

        while (i < source.Length)
        {
            char c = source[i];

            if (c == ' ' || c == '\t' || c == '\r' || c == '\n') { Advance(); continue; }

            if (c == '#') // comentario hasta fin de línea
            {
                while (i < source.Length && source[i] != '\n') Advance();
                continue;
            }

            if (c == '{') { tokens.Add(new Token(TokenType.LlaveAbre, "{", line, col)); Advance(); continue; }
            if (c == '}') { tokens.Add(new Token(TokenType.LlaveCierra, "}", line, col)); Advance(); continue; }

            if (c == '"')
            {
                int startLine = line, startCol = col;
                Advance();
                var sb = new StringBuilder();
                bool closed = false;
                while (i < source.Length)
                {
                    if (source[i] == '"') { closed = true; Advance(); break; }
                    if (source[i] == '\n') break;
                    sb.Append(source[i]);
                    Advance();
                }
                if (closed) tokens.Add(new Token(TokenType.Cadena, sb.ToString(), startLine, startCol));
                else errors.Add(new CompileError(CompilePhase.Lexico, startLine, "Cadena sin cerrar: falta la comilla de cierre (\")"));
                continue;
            }

            if (IsWordChar(c))
            {
                int startCol = col;
                var sb = new StringBuilder();
                while (i < source.Length && IsWordChar(source[i])) { sb.Append(source[i]); Advance(); }
                string word = sb.ToString();
                tokens.Add(new Token(Classify(word), word, line, startCol));
                continue;
            }

            errors.Add(new CompileError(CompilePhase.Lexico, line, $"Carácter no permitido: “{c}”"));
            Advance();
        }

        tokens.Add(new Token(TokenType.FinArchivo, "", line, col));
        return (tokens, errors);
    }

    private static TokenType Classify(string word)
    {
        if (Keywords.TryGetValue(word, out var kw)) return kw;
        if (AddressShape.IsMatch(word)) return TokenType.DireccionCidr;
        return TokenType.Identificador;
    }
}

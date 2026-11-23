using System.Text.Json;

namespace CompiladorRedes.Core;

public sealed class CompileResult
{
    public List<Token> Tokens { get; set; } = new();
    public ProgramNode? Ast { get; set; }
    public string AstJson { get; set; } = "";
    public List<CompileError> Errors { get; } = new();
    public string CiscoConfig { get; set; } = "";
    public string JsonConfig { get; set; } = "";
    public bool Success => Errors.Count == 0;
}

/// <summary>Punto de entrada del compilador: léxico → sintaxis → semántica → generación.</summary>
public static class NetworkCompiler
{
    public const int MaxSourceLength = 20_000;

    public static CompileResult Compile(string? source)
    {
        var result = new CompileResult();
        source ??= "";

        if (source.Length > MaxSourceLength)
        {
            result.Errors.Add(new CompileError(CompilePhase.Lexico, 1, $"El código fuente supera el máximo de {MaxSourceLength:N0} caracteres"));
            return result;
        }

        var (tokens, lexErrors) = Lexer.Tokenize(source);
        result.Tokens = tokens;
        if (lexErrors.Count > 0) { result.Errors.AddRange(lexErrors); return result; }

        var parsed = new Parser(tokens).Parse();
        if (parsed.Error is not null || parsed.Program is null)
        {
            if (parsed.Error is not null) result.Errors.Add(parsed.Error);
            return result;
        }

        result.Ast = parsed.Program;
        result.AstJson = JsonSerializer.Serialize(parsed.Program, JsonGenerator.Options);

        var semantic = SemanticAnalyzer.Analyze(parsed.Program);
        if (semantic.Count > 0) { result.Errors.AddRange(semantic); return result; }

        result.CiscoConfig = CiscoGenerator.Generate(parsed.Program);
        result.JsonConfig = JsonGenerator.Generate(parsed.Program);
        return result;
    }
}

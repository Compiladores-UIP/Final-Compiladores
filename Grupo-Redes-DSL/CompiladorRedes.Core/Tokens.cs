namespace CompiladorRedes.Core;

public enum TokenType
{
    Dispositivo, Interfaz, Ip, Ruta, Via, Descripcion, Apagada,
    LlaveAbre, LlaveCierra, Identificador, DireccionCidr, Cadena, FinArchivo
}

public sealed record Token(TokenType Type, string Lexeme, int Line, int Column);

public enum CompilePhase { Lexico, Sintactico, Semantico }

public sealed record CompileError(CompilePhase Phase, int Line, string Message);

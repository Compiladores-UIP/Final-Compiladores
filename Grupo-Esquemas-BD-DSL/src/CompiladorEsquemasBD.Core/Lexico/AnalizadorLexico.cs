using System.Globalization;
using System.Text;
using CompiladorEsquemasBD.Core.Errores;

namespace CompiladorEsquemasBD.Core.Lexico;

/// <summary>
/// FASE 1 — Análisis léxico (scanner).
/// Recorre el código fuente carácter por carácter, como un autómata finito,
/// y lo convierte en una secuencia de tokens. Ignora espacios y comentarios,
/// registra línea/columna y reporta errores léxicos sin detenerse.
/// </summary>
public sealed class AnalizadorLexico
{
    public const int LongitudMaximaIdentificador = 128;

    private readonly string _fuente;
    private readonly ListaDiagnosticos _diagnosticos;
    private int _posicion;
    private int _linea = 1;
    private int _columna = 1;

    public AnalizadorLexico(string fuente, ListaDiagnosticos diagnosticos)
    {
        // Se normalizan los saltos de línea de Windows (\r\n) para contar líneas de forma uniforme.
        _fuente = (fuente ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
        _diagnosticos = diagnosticos;
    }

    /// <summary>Produce la lista completa de tokens, terminada siempre en EOF.</summary>
    public IReadOnlyList<Token> Analizar()
    {
        var tokens = new List<Token>();
        while (true)
        {
            OmitirEspaciosYComentarios();
            if (FinDeFuente)
            {
                tokens.Add(new Token(TokenTipo.FinArchivo, "<EOF>", null, _linea, _columna));
                return tokens;
            }

            var token = SiguienteToken();
            if (token is not null) tokens.Add(token);
        }
    }

    // ------------------------------------------------------------------
    // Utilidades de lectura
    // ------------------------------------------------------------------

    private bool FinDeFuente => _posicion >= _fuente.Length;

    private char Actual => FinDeFuente ? '\0' : _fuente[_posicion];

    private char Mirar(int desplazamiento = 1) =>
        _posicion + desplazamiento < _fuente.Length ? _fuente[_posicion + desplazamiento] : '\0';

    private char Avanzar()
    {
        var c = _fuente[_posicion++];
        if (c == '\n')
        {
            _linea++;
            _columna = 1;
        }
        else
        {
            _columna++;
        }
        return c;
    }

    private static bool EsInicioIdentificador(char c) => char.IsLetter(c) || c == '_';

    private static bool EsParteIdentificador(char c) => char.IsLetterOrDigit(c) || c == '_';

    // ------------------------------------------------------------------
    // Espacios en blanco y comentarios
    // ------------------------------------------------------------------

    private void OmitirEspaciosYComentarios()
    {
        while (!FinDeFuente)
        {
            var c = Actual;

            if (char.IsWhiteSpace(c) || c == '﻿')
            {
                Avanzar();
                continue;
            }

            // Comentario de línea: // ...
            if (c == '/' && Mirar() == '/')
            {
                while (!FinDeFuente && Actual != '\n') Avanzar();
                continue;
            }

            // Comentario de bloque: /* ... */
            if (c == '/' && Mirar() == '*')
            {
                int linea = _linea, columna = _columna;
                Avanzar();
                Avanzar();
                var cerrado = false;
                while (!FinDeFuente)
                {
                    if (Actual == '*' && Mirar() == '/')
                    {
                        Avanzar();
                        Avanzar();
                        cerrado = true;
                        break;
                    }
                    Avanzar();
                }

                if (!cerrado)
                {
                    _diagnosticos.Error(CatalogoErrores.ComentarioSinCerrar, FaseCompilacion.Lexico,
                        "Comentario de bloque sin cerrar: falta '*/'.", linea, columna,
                        "Cierre el comentario con */.");
                }
                continue;
            }

            return;
        }
    }

    // ------------------------------------------------------------------
    // Reconocimiento de tokens
    // ------------------------------------------------------------------

    private Token? SiguienteToken()
    {
        int linea = _linea, columna = _columna;
        var c = Actual;

        if (EsInicioIdentificador(c)) return LeerIdentificadorOPalabraReservada(linea, columna);
        if (char.IsDigit(c) || (c == '-' && char.IsDigit(Mirar()))) return LeerNumero(linea, columna);
        if (c == '"') return LeerCadena(linea, columna);

        // Operadores de dos caracteres: >= <= <> !=
        var siguiente = Mirar();
        TokenTipo? doble = (c, siguiente) switch
        {
            ('>', '=') => TokenTipo.MayorIgual,
            ('<', '=') => TokenTipo.MenorIgual,
            ('<', '>') => TokenTipo.Distinto,
            ('!', '=') => TokenTipo.Distinto,
            _ => null
        };
        if (doble is not null)
        {
            Avanzar();
            Avanzar();
            return new Token(doble.Value, $"{c}{siguiente}", null, linea, columna);
        }

        TokenTipo? simbolo = c switch
        {
            '{' => TokenTipo.LlaveAbre,
            '}' => TokenTipo.LlaveCierra,
            '(' => TokenTipo.ParenAbre,
            ')' => TokenTipo.ParenCierra,
            ':' => TokenTipo.DosPuntos,
            ',' => TokenTipo.Coma,
            '.' => TokenTipo.Punto,
            '>' => TokenTipo.Mayor,
            '<' => TokenTipo.Menor,
            '=' => TokenTipo.Igual,
            _ => null
        };

        Avanzar();
        if (simbolo is not null) return new Token(simbolo.Value, c.ToString(), null, linea, columna);

        // Carácter fuera del alfabeto del lenguaje: se reporta y se descarta (recuperación).
        string? sugerencia = c switch
        {
            ';' => "EsquemaDSL no usa ';': cada columna va en su propia línea.",
            '[' or ']' => "Use llaves { } para abrir y cerrar el bloque de la tabla.",
            '\'' => "Las cadenas se escriben con comillas dobles \"...\".",
            '`' => "No hace falta delimitar los nombres: el compilador los delimita en cada motor.",
            _ => null
        };
        _diagnosticos.Error(CatalogoErrores.CaracterNoValido, FaseCompilacion.Lexico,
            $"Carácter no válido '{c}'.", linea, columna, sugerencia);
        return null;
    }

    private Token LeerIdentificadorOPalabraReservada(int linea, int columna)
    {
        var inicio = _posicion;
        while (!FinDeFuente && EsParteIdentificador(Actual)) Avanzar();
        var lexema = _fuente[inicio.._posicion];

        if (lexema.Any(ch => ch > 127))
        {
            _diagnosticos.Error(CatalogoErrores.IdentificadorNoAscii, FaseCompilacion.Lexico,
                $"El identificador '{lexema}' contiene caracteres no permitidos (ñ o tildes).", linea, columna,
                "Use solo letras sin tilde, dígitos y '_' (por ejemplo 'anio' en lugar de 'año').");
        }

        if (lexema.Length > LongitudMaximaIdentificador)
        {
            _diagnosticos.Error(CatalogoErrores.IdentificadorLargo, FaseCompilacion.Lexico,
                $"El identificador '{lexema[..20]}...' supera {LongitudMaximaIdentificador} caracteres.", linea, columna);
        }

        if (PalabrasReservadas.Tabla.TryGetValue(lexema, out var tipo))
            return new Token(tipo, lexema, null, linea, columna);

        if (PalabrasReservadas.Tipos.Contains(lexema))
            return new Token(TokenTipo.TipoDato, lexema, lexema, linea, columna);

        return new Token(TokenTipo.Identificador, lexema, lexema, linea, columna);
    }

    private Token LeerNumero(int linea, int columna)
    {
        var inicio = _posicion;
        if (Actual == '-') Avanzar();
        while (char.IsDigit(Actual)) Avanzar();

        var malFormado = false;
        if (Actual == '.')
        {
            Avanzar();
            if (!char.IsDigit(Actual)) malFormado = true;
            while (char.IsDigit(Actual)) Avanzar();
        }

        // Un número no puede ir pegado a letras: 12abc
        if (EsInicioIdentificador(Actual))
        {
            malFormado = true;
            while (!FinDeFuente && EsParteIdentificador(Actual)) Avanzar();
        }

        var lexema = _fuente[inicio.._posicion];
        if (malFormado || !decimal.TryParse(lexema, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var valor))
        {
            _diagnosticos.Error(CatalogoErrores.NumeroMalFormado, FaseCompilacion.Lexico,
                $"Número mal formado '{lexema}'.", linea, columna,
                "Escriba enteros (10) o decimales con punto y dígitos a ambos lados (10.5).");
            valor = 0;
        }

        return new Token(TokenTipo.Numero, lexema, valor, linea, columna);
    }

    private Token LeerCadena(int linea, int columna)
    {
        var inicio = _posicion;
        Avanzar(); // comilla de apertura
        var valor = new StringBuilder();

        while (true)
        {
            if (FinDeFuente || Actual == '\n')
            {
                _diagnosticos.Error(CatalogoErrores.CadenaSinCerrar, FaseCompilacion.Lexico,
                    "Cadena sin cerrar: falta la comilla doble final.", linea, columna,
                    "Cierre la cadena con \" en la misma línea.");
                break;
            }

            var c = Avanzar();
            if (c == '"') break;

            if (c == '\\')
            {
                int lineaEscape = _linea, columnaEscape = _columna - 1;
                var siguiente = FinDeFuente ? '\0' : Avanzar();
                switch (siguiente)
                {
                    case '"': valor.Append('"'); break;
                    case '\\': valor.Append('\\'); break;
                    case 'n': valor.Append('\n'); break;
                    case 't': valor.Append('\t'); break;
                    default:
                        _diagnosticos.Error(CatalogoErrores.EscapeNoValido, FaseCompilacion.Lexico,
                            $"Secuencia de escape no válida '\\{siguiente}'.", lineaEscape, columnaEscape,
                            "Escapes permitidos: \\\" \\\\ \\n \\t.");
                        valor.Append(siguiente);
                        break;
                }
                continue;
            }

            valor.Append(c);
        }

        return new Token(TokenTipo.Cadena, _fuente[inicio.._posicion], valor.ToString(), linea, columna);
    }
}

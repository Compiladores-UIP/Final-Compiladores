namespace CompiladorEsquemasBD.Core.Lexico;

/// <summary>
/// Tabla de palabras reservadas del lenguaje. Las palabras reservadas y los
/// tipos se escriben en MAYÚSCULAS; la tabla distingue mayúsculas para que
/// "Tabla" o "texto" sean identificadores válidos (con sugerencia si se
/// usan por error en lugar de la palabra reservada).
/// </summary>
public static class PalabrasReservadas
{
    public static IReadOnlyDictionary<string, TokenTipo> Tabla { get; } = new Dictionary<string, TokenTipo>(StringComparer.Ordinal)
    {
        ["BASEDATOS"] = TokenTipo.BaseDatos,
        ["TABLA"] = TokenTipo.Tabla,
        ["INDICE"] = TokenTipo.Indice,
        ["EN"] = TokenTipo.En,
        ["DESCRIPCION"] = TokenTipo.Descripcion,
        ["MOTOR"] = TokenTipo.Motor,

        ["PK"] = TokenTipo.Pk,
        ["FK"] = TokenTipo.Fk,
        ["UNICO"] = TokenTipo.Unico,
        ["NO_NULO"] = TokenTipo.NoNulo,
        ["NULO"] = TokenTipo.Nulo,
        ["AUTOINCREMENTO"] = TokenTipo.Autoincremento,
        ["DEFECTO"] = TokenTipo.Defecto,
        ["VERIFICAR"] = TokenTipo.Verificar,
        ["ENTRE"] = TokenTipo.Entre,
        ["Y"] = TokenTipo.Y,

        ["EN_BORRAR"] = TokenTipo.EnBorrar,
        ["EN_ACTUALIZAR"] = TokenTipo.EnActualizar,
        ["CASCADA"] = TokenTipo.Cascada,
        ["RESTRINGIR"] = TokenTipo.Restringir,

        ["VERDADERO"] = TokenTipo.Verdadero,
        ["FALSO"] = TokenTipo.Falso,
        ["AHORA"] = TokenTipo.Ahora,

        ["SQLSERVER"] = TokenTipo.SqlServer,
        ["MYSQL"] = TokenTipo.MySql,
        ["POSTGRESQL"] = TokenTipo.PostgreSql,
        ["SQLITE"] = TokenTipo.Sqlite,
    };

    /// <summary>Tipos de dato del lenguaje (token TIPO_DATO).</summary>
    public static IReadOnlySet<string> Tipos { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "ENTERO", "ENTERO_LARGO", "DECIMAL", "REAL", "TEXTO", "TEXTO_LARGO",
        "CARACTER", "BOOLEANO", "FECHA", "FECHAHORA", "UUID"
    };

    /// <summary>Palabra reservada o tipo que coincide ignorando mayúsculas (para sugerencias).</summary>
    public static string? BuscarSinDistinguirMayusculas(string lexema)
    {
        foreach (var palabra in Tabla.Keys)
            if (string.Equals(palabra, lexema, StringComparison.OrdinalIgnoreCase)) return palabra;
        foreach (var tipo in Tipos)
            if (string.Equals(tipo, lexema, StringComparison.OrdinalIgnoreCase)) return tipo;
        return null;
    }

    /// <summary>¿El token puede iniciar una restricción de columna?</summary>
    public static bool EsRestriccion(TokenTipo tipo) =>
        tipo is TokenTipo.Pk or TokenTipo.Fk or TokenTipo.Unico or TokenTipo.NoNulo or TokenTipo.Nulo
            or TokenTipo.Autoincremento or TokenTipo.Defecto or TokenTipo.Verificar
            or TokenTipo.EnBorrar or TokenTipo.EnActualizar;

    public static bool EsOperador(TokenTipo tipo) =>
        tipo is TokenTipo.Mayor or TokenTipo.MayorIgual or TokenTipo.Menor or TokenTipo.MenorIgual
            or TokenTipo.Igual or TokenTipo.Distinto;

    public static bool EsMotor(TokenTipo tipo) =>
        tipo is TokenTipo.SqlServer or TokenTipo.MySql or TokenTipo.PostgreSql or TokenTipo.Sqlite;

    /// <summary>¿El token es una palabra reservada (y no un identificador)?</summary>
    public static bool EsPalabraReservada(TokenTipo tipo) => tipo <= TokenTipo.TipoDato;
}

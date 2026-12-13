namespace CompiladorEsquemasBD.Core.Lexico;

/// <summary>Tipos de token (categorías léxicas) del lenguaje EsquemaDSL.</summary>
public enum TokenTipo
{
    // Palabras reservadas de estructura
    BaseDatos,
    Tabla,
    Indice,
    En,
    Descripcion,
    Motor,

    // Restricciones de columna y de tabla
    Pk,
    Fk,
    Unico,
    NoNulo,
    Nulo,
    Autoincremento,
    Defecto,
    Verificar,
    Entre,
    Y,

    // Acciones referenciales
    EnBorrar,
    EnActualizar,
    Cascada,
    Restringir,

    // Literales con palabra reservada
    Verdadero,
    Falso,
    Ahora,

    // Motores de base de datos
    SqlServer,
    MySql,
    PostgreSql,
    Sqlite,

    // Tipos de dato (ENTERO, TEXTO, DECIMAL...)
    TipoDato,

    // Identificadores y literales
    Identificador,
    Numero,
    Cadena,

    // Operadores de comparación (VERIFICAR)
    Mayor,
    MayorIgual,
    Menor,
    MenorIgual,
    Igual,
    Distinto,

    // Símbolos
    LlaveAbre,
    LlaveCierra,
    ParenAbre,
    ParenCierra,
    DosPuntos,
    Coma,
    Punto,

    FinArchivo
}

/// <summary>
/// Unidad léxica reconocida por el analizador léxico: tipo, lexema, valor
/// (para números y cadenas) y posición exacta en el código fuente.
/// </summary>
public sealed record Token(TokenTipo Tipo, string Lexema, object? Valor, int Linea, int Columna)
{
    /// <summary>Categoría legible usada en la tabla de tokens.</summary>
    public string Categoria => Tipo switch
    {
        TokenTipo.BaseDatos or TokenTipo.Tabla or TokenTipo.Indice or TokenTipo.En
            or TokenTipo.Descripcion or TokenTipo.Motor => "Palabra reservada",
        TokenTipo.Pk or TokenTipo.Fk or TokenTipo.Unico or TokenTipo.NoNulo or TokenTipo.Nulo
            or TokenTipo.Autoincremento or TokenTipo.Defecto or TokenTipo.Verificar
            or TokenTipo.Entre or TokenTipo.Y => "Restricción",
        TokenTipo.EnBorrar or TokenTipo.EnActualizar or TokenTipo.Cascada or TokenTipo.Restringir => "Acción referencial",
        TokenTipo.Verdadero or TokenTipo.Falso or TokenTipo.Ahora => "Literal reservado",
        TokenTipo.SqlServer or TokenTipo.MySql or TokenTipo.PostgreSql or TokenTipo.Sqlite => "Motor de BD",
        TokenTipo.TipoDato => "Tipo de dato",
        TokenTipo.Identificador => "Identificador",
        TokenTipo.Numero => "Literal numérico",
        TokenTipo.Cadena => "Literal de cadena",
        TokenTipo.Mayor or TokenTipo.MayorIgual or TokenTipo.Menor or TokenTipo.MenorIgual
            or TokenTipo.Igual or TokenTipo.Distinto => "Operador",
        TokenTipo.FinArchivo => "Fin de archivo",
        _ => "Símbolo"
    };

    /// <summary>Nombre del token en mayúsculas, estilo libro de compiladores.</summary>
    public string NombreToken => Tipo switch
    {
        TokenTipo.BaseDatos => "BASEDATOS",
        TokenTipo.NoNulo => "NO_NULO",
        TokenTipo.EnBorrar => "EN_BORRAR",
        TokenTipo.EnActualizar => "EN_ACTUALIZAR",
        TokenTipo.TipoDato => "TIPO_DATO",
        TokenTipo.MayorIgual => "MAYOR_IGUAL",
        TokenTipo.MenorIgual => "MENOR_IGUAL",
        TokenTipo.LlaveAbre => "LLAVE_ABRE",
        TokenTipo.LlaveCierra => "LLAVE_CIERRA",
        TokenTipo.ParenAbre => "PAREN_ABRE",
        TokenTipo.ParenCierra => "PAREN_CIERRA",
        TokenTipo.DosPuntos => "DOS_PUNTOS",
        TokenTipo.FinArchivo => "EOF",
        _ => Tipo.ToString().ToUpperInvariant()
    };

    public override string ToString() => $"{NombreToken,-14} '{Lexema}' ({Linea}:{Columna})";
}

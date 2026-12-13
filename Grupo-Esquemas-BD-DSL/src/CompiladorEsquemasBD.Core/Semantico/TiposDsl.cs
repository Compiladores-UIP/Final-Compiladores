namespace CompiladorEsquemasBD.Core.Semantico;

/// <summary>Familia de un tipo: decide qué valores y restricciones admite.</summary>
public enum FamiliaTipo
{
    Entero,
    Decimal,
    Real,
    Texto,
    Booleano,
    Fecha,
    Uuid
}

/// <summary>Parámetros que admite un tipo: ninguno, longitud (n) o precisión y escala (p, s).</summary>
public enum ParametrosTipo
{
    Ninguno,
    Longitud,
    PrecisionEscala
}

/// <summary>Información de un tipo del lenguaje.</summary>
public sealed record InfoTipo(
    string Dsl,
    FamiliaTipo Familia,
    ParametrosTipo Parametros,
    bool AdmiteLlavePrimaria,
    bool AdmiteUnico,
    string Descripcion)
{
    public bool EsNumerico => Familia is FamiliaTipo.Entero or FamiliaTipo.Decimal or FamiliaTipo.Real;

    public bool EsEntero => Familia == FamiliaTipo.Entero;
}

/// <summary>Sistema de tipos del lenguaje EsquemaDSL.</summary>
public static class TiposDsl
{
    public const int LongitudTextoPorDefecto = 255;
    public const int LongitudTextoMaxima = 4000;
    public const int PrecisionPorDefecto = 18;
    public const int EscalaPorDefecto = 2;

    public static IReadOnlyDictionary<string, InfoTipo> Tabla { get; } = new Dictionary<string, InfoTipo>(StringComparer.Ordinal)
    {
        ["ENTERO"] = new("ENTERO", FamiliaTipo.Entero, ParametrosTipo.Ninguno, true, true, "Entero de 32 bits"),
        ["ENTERO_LARGO"] = new("ENTERO_LARGO", FamiliaTipo.Entero, ParametrosTipo.Ninguno, true, true, "Entero de 64 bits"),
        ["DECIMAL"] = new("DECIMAL", FamiliaTipo.Decimal, ParametrosTipo.PrecisionEscala, true, true, "Número exacto DECIMAL(p, s); por defecto (18, 2)"),
        ["REAL"] = new("REAL", FamiliaTipo.Real, ParametrosTipo.Ninguno, false, true, "Número de punto flotante (doble precisión)"),
        ["TEXTO"] = new("TEXTO", FamiliaTipo.Texto, ParametrosTipo.Longitud, true, true, "Texto variable TEXTO(n); por defecto 255"),
        ["TEXTO_LARGO"] = new("TEXTO_LARGO", FamiliaTipo.Texto, ParametrosTipo.Ninguno, false, false, "Texto sin límite práctico"),
        ["CARACTER"] = new("CARACTER", FamiliaTipo.Texto, ParametrosTipo.Longitud, true, true, "Texto de longitud fija CARACTER(n); por defecto 1"),
        ["BOOLEANO"] = new("BOOLEANO", FamiliaTipo.Booleano, ParametrosTipo.Ninguno, false, false, "Verdadero o falso"),
        ["FECHA"] = new("FECHA", FamiliaTipo.Fecha, ParametrosTipo.Ninguno, true, true, "Fecha sin hora"),
        ["FECHAHORA"] = new("FECHAHORA", FamiliaTipo.Fecha, ParametrosTipo.Ninguno, true, true, "Fecha y hora"),
        ["UUID"] = new("UUID", FamiliaTipo.Uuid, ParametrosTipo.Ninguno, true, true, "Identificador único global"),
    };

    /// <summary>Errores frecuentes → tipo correcto, para sugerencias en SEM003.</summary>
    private static readonly IReadOnlyDictionary<string, string> Sinonimos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["INT"] = "ENTERO", ["INTEGER"] = "ENTERO", ["NUMERO"] = "ENTERO", ["SMALLINT"] = "ENTERO",
        ["BIGINT"] = "ENTERO_LARGO", ["LONG"] = "ENTERO_LARGO", ["LARGO"] = "ENTERO_LARGO",
        ["NUMERIC"] = "DECIMAL", ["DINERO"] = "DECIMAL", ["MONEY"] = "DECIMAL", ["MONEDA"] = "DECIMAL",
        ["FLOAT"] = "REAL", ["DOUBLE"] = "REAL", ["FLOTANTE"] = "REAL",
        ["VARCHAR"] = "TEXTO", ["NVARCHAR"] = "TEXTO", ["STRING"] = "TEXTO", ["CADENA"] = "TEXTO",
        ["TEXT"] = "TEXTO_LARGO", ["CHAR"] = "CARACTER", ["NCHAR"] = "CARACTER",
        ["BOOL"] = "BOOLEANO", ["BOOLEAN"] = "BOOLEANO", ["BIT"] = "BOOLEANO", ["LOGICO"] = "BOOLEANO",
        ["DATE"] = "FECHA", ["DATETIME"] = "FECHAHORA", ["TIMESTAMP"] = "FECHAHORA", ["DATETIME2"] = "FECHAHORA",
        ["GUID"] = "UUID", ["UNIQUEIDENTIFIER"] = "UUID",
    };

    public static InfoTipo? Obtener(string nombre) => Tabla.TryGetValue(nombre, out var info) ? info : null;

    public static string? Sugerir(string nombre)
    {
        if (Sinonimos.TryGetValue(nombre, out var sinonimo)) return sinonimo;
        foreach (var tipo in Tabla.Keys)
            if (string.Equals(tipo, nombre, StringComparison.OrdinalIgnoreCase)) return tipo;
        return Sugerencias.MasParecida(nombre.ToUpperInvariant(), Tabla.Keys);
    }
}

/// <summary>Sugerencias "¿quiso decir...?" basadas en la distancia de Levenshtein.</summary>
public static class Sugerencias
{
    public static string? MasParecida(string palabra, IEnumerable<string> candidatos, int distanciaMaxima = 2)
    {
        string? mejor = null;
        var mejorDistancia = int.MaxValue;
        foreach (var candidato in candidatos)
        {
            var d = Distancia(palabra.ToLowerInvariant(), candidato.ToLowerInvariant());
            if (d < mejorDistancia)
            {
                mejor = candidato;
                mejorDistancia = d;
            }
        }

        return mejorDistancia <= distanciaMaxima && mejorDistancia < palabra.Length ? mejor : null;
    }

    /// <summary>Distancia de edición de Levenshtein (programación dinámica).</summary>
    public static int Distancia(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) d[0, j] = j;

        for (var i = 1; i <= a.Length; i++)
        for (var j = 1; j <= b.Length; j++)
        {
            var costo = a[i - 1] == b[j - 1] ? 0 : 1;
            d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + costo);
        }

        return d[a.Length, b.Length];
    }
}

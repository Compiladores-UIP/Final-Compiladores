using System.Globalization;

namespace CompiladorEsquemasBD.Core.AST;

/// <summary>
/// Nodo base del Árbol de Sintaxis Abstracta (AST). Cada nodo guarda su
/// posición en el código fuente para que el análisis semántico pueda
/// reportar errores exactos.
/// </summary>
public abstract class NodoAst
{
    protected NodoAst(int linea, int columna)
    {
        Linea = linea;
        Columna = columna;
    }

    public int Linea { get; }

    public int Columna { get; }

    /// <summary>Texto con el que se muestra el nodo en el árbol.</summary>
    public abstract string Etiqueta { get; }

    /// <summary>Hijos del nodo, en orden.</summary>
    public abstract IEnumerable<NodoAst> Hijos { get; }

    protected static string Num(decimal valor) => valor.ToString(CultureInfo.InvariantCulture);
}

/// <summary>Raíz: programa = [ basedatos ] { tabla | indice }.</summary>
public sealed class ProgramaNodo : NodoAst
{
    public ProgramaNodo() : base(1, 1) { }

    public BaseDatosNodo? BaseDatos { get; set; }

    public List<TablaNodo> Tablas { get; } = new();

    public List<IndiceNodo> Indices { get; } = new();

    public override string Etiqueta => "Programa";

    public override IEnumerable<NodoAst> Hijos =>
        (BaseDatos is null ? Enumerable.Empty<NodoAst>() : new NodoAst[] { BaseDatos })
        .Concat(Tablas).Concat(Indices);
}

/// <summary>BASEDATOS Nombre { opciones }.</summary>
public sealed class BaseDatosNodo : NodoAst
{
    public BaseDatosNodo(string nombre, int linea, int columna) : base(linea, columna) => Nombre = nombre;

    public string Nombre { get; }

    public List<OpcionBdNodo> Opciones { get; } = new();

    public override string Etiqueta => $"BaseDatos: {Nombre}";

    public override IEnumerable<NodoAst> Hijos => Opciones;
}

public enum TipoOpcionBd
{
    Descripcion,
    Motor
}

/// <summary>Opción del bloque BASEDATOS: DESCRIPCION "..." o MOTOR SQLSERVER.</summary>
public sealed class OpcionBdNodo : NodoAst
{
    public OpcionBdNodo(TipoOpcionBd tipo, string valor, int linea, int columna) : base(linea, columna)
    {
        Tipo = tipo;
        Valor = valor;
    }

    public TipoOpcionBd Tipo { get; }

    public string Valor { get; }

    public override string Etiqueta => Tipo == TipoOpcionBd.Motor ? $"Opción: MOTOR {Valor}" : $"Opción: DESCRIPCION \"{Valor}\"";

    public override IEnumerable<NodoAst> Hijos => Array.Empty<NodoAst>();
}

/// <summary>TABLA Nombre { columnas y restricciones de tabla }.</summary>
public sealed class TablaNodo : NodoAst
{
    public TablaNodo(string nombre, int linea, int columna) : base(linea, columna) => Nombre = nombre;

    public string Nombre { get; }

    public List<ColumnaNodo> Columnas { get; } = new();

    public List<RestriccionTablaNodo> Restricciones { get; } = new();

    public override string Etiqueta => $"Tabla: {Nombre}";

    public override IEnumerable<NodoAst> Hijos => Columnas.Cast<NodoAst>().Concat(Restricciones);
}

/// <summary>columna = IDENT ":" tipo { restriccion }.</summary>
public sealed class ColumnaNodo : NodoAst
{
    public ColumnaNodo(string nombre, TipoNodo tipo, int linea, int columna) : base(linea, columna)
    {
        Nombre = nombre;
        Tipo = tipo;
    }

    public string Nombre { get; }

    public TipoNodo Tipo { get; }

    public List<RestriccionNodo> Restricciones { get; } = new();

    public bool Tiene(TipoRestriccion tipo) => Restricciones.Any(r => r.Tipo == tipo);

    public RestriccionNodo? Obtener(TipoRestriccion tipo) => Restricciones.FirstOrDefault(r => r.Tipo == tipo);

    public override string Etiqueta => $"Columna: {Nombre}";

    public override IEnumerable<NodoAst> Hijos => new NodoAst[] { Tipo }.Concat(Restricciones);
}

/// <summary>Tipo de una columna con parámetros opcionales: TEXTO(100), DECIMAL(10, 2).</summary>
public sealed class TipoNodo : NodoAst
{
    public TipoNodo(string nombre, bool esPrimitivo, int linea, int columna) : base(linea, columna)
    {
        Nombre = nombre;
        EsPrimitivo = esPrimitivo;
    }

    public string Nombre { get; }

    public bool EsPrimitivo { get; }

    public List<decimal> Parametros { get; } = new();

    public string Texto => Parametros.Count == 0 ? Nombre : $"{Nombre}({string.Join(", ", Parametros.Select(Num))})";

    public override string Etiqueta => $"Tipo: {Texto}";

    public override IEnumerable<NodoAst> Hijos => Array.Empty<NodoAst>();
}

public enum TipoRestriccion
{
    Pk,
    Fk,
    Unico,
    NoNulo,
    Nulo,
    Autoincremento,
    Defecto,
    Verificar,
    EnBorrar,
    EnActualizar
}

public enum AccionReferencial
{
    Cascada,
    Restringir,
    Nulo
}

/// <summary>Restricción de columna: PK, FK(Tabla.Columna), UNICO, NO_NULO, DEFECTO valor, VERIFICAR(...)...</summary>
public sealed class RestriccionNodo : NodoAst
{
    public RestriccionNodo(TipoRestriccion tipo, int linea, int columna) : base(linea, columna) => Tipo = tipo;

    public TipoRestriccion Tipo { get; }

    /// <summary>Para FK: tabla referenciada (null = se infiere del nombre de la columna).</summary>
    public string? TablaReferenciada { get; set; }

    /// <summary>Para FK: columna referenciada (null = la llave primaria de la tabla).</summary>
    public string? ColumnaReferenciada { get; set; }

    /// <summary>Para EN_BORRAR / EN_ACTUALIZAR.</summary>
    public AccionReferencial? Accion { get; set; }

    /// <summary>Para DEFECTO.</summary>
    public ValorNodo? Valor { get; set; }

    /// <summary>Para VERIFICAR.</summary>
    public CondicionNodo? Condicion { get; set; }

    public string NombreDsl => Tipo switch
    {
        TipoRestriccion.NoNulo => "NO_NULO",
        TipoRestriccion.EnBorrar => "EN_BORRAR",
        TipoRestriccion.EnActualizar => "EN_ACTUALIZAR",
        _ => Tipo.ToString().ToUpperInvariant()
    };

    public override string Etiqueta => Tipo switch
    {
        TipoRestriccion.Fk => TablaReferenciada is null
            ? "Restricción: FK (inferida)"
            : $"Restricción: FK({TablaReferenciada}{(ColumnaReferenciada is null ? "" : "." + ColumnaReferenciada)})",
        TipoRestriccion.Defecto => $"Restricción: DEFECTO {Valor?.Texto}",
        TipoRestriccion.Verificar => $"Restricción: VERIFICAR({Condicion?.Texto})",
        TipoRestriccion.EnBorrar or TipoRestriccion.EnActualizar => $"Restricción: {NombreDsl} {Accion.ToString()!.ToUpperInvariant()}",
        _ => $"Restricción: {NombreDsl}"
    };

    public override IEnumerable<NodoAst> Hijos => Array.Empty<NodoAst>();
}

public enum TipoValor
{
    Numero,
    Cadena,
    Booleano,
    Ahora,
    Nulo
}

/// <summary>Literal usado en DEFECTO y VERIFICAR.</summary>
public sealed record ValorNodo(TipoValor Tipo, decimal Numero, string Cadena, bool Booleano, int Linea, int Columna)
{
    public string Texto => Tipo switch
    {
        TipoValor.Numero => Numero.ToString(CultureInfo.InvariantCulture),
        TipoValor.Cadena => $"\"{Cadena}\"",
        TipoValor.Booleano => Booleano ? "VERDADERO" : "FALSO",
        TipoValor.Ahora => "AHORA",
        _ => "NULO"
    };
}

public enum TipoCondicion
{
    Comparacion,
    Entre,
    En
}

/// <summary>Condición de VERIFICAR: "> 0", "ENTRE 1 Y 10" o "EN ("A", "B")".</summary>
public sealed class CondicionNodo
{
    public required TipoCondicion Tipo { get; init; }

    /// <summary>Operador para comparaciones: &gt; &gt;= &lt; &lt;= = &lt;&gt;.</summary>
    public string? Operador { get; init; }

    public List<ValorNodo> Valores { get; } = new();

    public string Texto => Tipo switch
    {
        TipoCondicion.Comparacion => $"{Operador} {Valores[0].Texto}",
        TipoCondicion.Entre => $"ENTRE {Valores[0].Texto} Y {Valores[1].Texto}",
        _ => $"EN ({string.Join(", ", Valores.Select(v => v.Texto))})"
    };
}

/// <summary>Restricción de tabla: PK(col1, col2) o UNICO(col1, col2).</summary>
public sealed class RestriccionTablaNodo : NodoAst
{
    public RestriccionTablaNodo(bool esPk, int linea, int columna) : base(linea, columna) => EsPk = esPk;

    public bool EsPk { get; }

    public List<(string Nombre, int Linea, int Columna)> Columnas { get; } = new();

    public override string Etiqueta => $"Restricción de tabla: {(EsPk ? "PK" : "UNICO")}({string.Join(", ", Columnas.Select(c => c.Nombre))})";

    public override IEnumerable<NodoAst> Hijos => Array.Empty<NodoAst>();
}

/// <summary>INDICE Nombre EN Tabla(col1, col2) [UNICO].</summary>
public sealed class IndiceNodo : NodoAst
{
    public IndiceNodo(string nombre, string tabla, int linea, int columna) : base(linea, columna)
    {
        Nombre = nombre;
        Tabla = tabla;
    }

    public string Nombre { get; }

    public string Tabla { get; }

    public bool Unico { get; set; }

    public List<(string Nombre, int Linea, int Columna)> Columnas { get; } = new();

    public override string Etiqueta => $"Índice{(Unico ? " único" : "")}: {Nombre} EN {Tabla}({string.Join(", ", Columnas.Select(c => c.Nombre))})";

    public override IEnumerable<NodoAst> Hijos => Array.Empty<NodoAst>();
}

using CompiladorEsquemasBD.Core.AST;
using CompiladorEsquemasBD.Core.Semantico;

namespace CompiladorEsquemasBD.Core.Modelo;

/// <summary>Motores de base de datos para los que se genera código.</summary>
public enum MotorBd
{
    SqlServer,
    MySql,
    PostgreSql,
    Sqlite
}

/// <summary>
/// Representación intermedia (RI) del programa: el AST ya validado, con
/// tipos y parámetros resueltos, llaves foráneas enlazadas a su tabla y
/// columna destino, nombres de restricciones calculados y un orden de
/// creación que respeta las dependencias. Es la entrada de los generadores.
/// </summary>
public sealed class ModeloEsquema
{
    public required string Nombre { get; init; }

    public string? Descripcion { get; init; }

    public MotorBd MotorPreferido { get; init; } = MotorBd.SqlServer;

    public List<TablaModelo> Tablas { get; } = new();

    public List<IndiceModelo> Indices { get; } = new();

    /// <summary>Tablas ordenadas para que cada tabla se cree después de las que referencia.</summary>
    public List<TablaModelo> OrdenCreacion { get; } = new();

    /// <summary>true si las llaves foráneas forman un ciclo (A → B → A).</summary>
    public bool TieneCiclos { get; set; }

    public IEnumerable<LlaveForaneaModelo> LlavesForaneas => Tablas.SelectMany(t => t.LlavesForaneas);

    public int CantidadRestricciones => Tablas.Sum(t => t.CantidadRestricciones);

    public TablaModelo? BuscarTabla(string nombre) =>
        Tablas.FirstOrDefault(t => string.Equals(t.Nombre, nombre, StringComparison.OrdinalIgnoreCase));
}

/// <summary>Tabla del esquema.</summary>
public sealed class TablaModelo
{
    public required string Nombre { get; init; }

    public int Linea { get; init; }

    public List<ColumnaModelo> Columnas { get; } = new();

    /// <summary>Columnas de la llave primaria (una o varias si es compuesta).</summary>
    public List<ColumnaModelo> LlavePrimaria { get; } = new();

    /// <summary>Restricciones UNIQUE (de una o varias columnas).</summary>
    public List<List<ColumnaModelo>> Unicos { get; } = new();

    public List<LlaveForaneaModelo> LlavesForaneas { get; } = new();

    public bool LlavePrimariaCompuesta => LlavePrimaria.Count > 1;

    public string NombrePk => Nombres.Restriccion("PK", Nombre);

    /// <summary>Tabla intermedia N:M: su PK compuesta incluye llaves foráneas hacia dos o más tablas.</summary>
    public bool EsTablaIntermedia =>
        LlavePrimariaCompuesta
        && LlavesForaneas.Where(f => LlavePrimaria.Contains(f.Columna)).Select(f => f.TablaDestino).Distinct().Count() >= 2;

    public int CantidadRestricciones =>
        1 + Unicos.Count + LlavesForaneas.Count
        + Columnas.Count(c => c.Verificar is not null)
        + Columnas.Count(c => c.Defecto is not null)
        + Columnas.Count(c => c.NoNulo && !c.EsPk);

    public ColumnaModelo? BuscarColumna(string nombre) =>
        Columnas.FirstOrDefault(c => string.Equals(c.Nombre, nombre, StringComparison.OrdinalIgnoreCase));
}

/// <summary>Columna de una tabla con su tipo y restricciones ya validados.</summary>
public sealed class ColumnaModelo
{
    public required string Nombre { get; init; }

    public required InfoTipo Tipo { get; init; }

    public int Linea { get; init; }

    /// <summary>Longitud para TEXTO y CARACTER.</summary>
    public int? Longitud { get; init; }

    public int? Precision { get; init; }

    public int? Escala { get; init; }

    public bool EsPk { get; set; }

    public bool NoNulo { get; set; }

    public bool Unico { get; init; }

    public bool Autoincremento { get; init; }

    public ValorNodo? Defecto { get; init; }

    public CondicionNodo? Verificar { get; init; }

    /// <summary>Tipo escrito como en el lenguaje, con sus parámetros (TEXTO(100), DECIMAL(10, 2)).</summary>
    public string TipoDsl => Tipo.Parametros switch
    {
        ParametrosTipo.Longitud => $"{Tipo.Dsl}({Longitud})",
        ParametrosTipo.PrecisionEscala => $"{Tipo.Dsl}({Precision}, {Escala})",
        _ => Tipo.Dsl
    };

    public bool Nulable => !NoNulo && !EsPk;
}

/// <summary>Llave foránea ya resuelta: columna origen → tabla.columna destino.</summary>
public sealed class LlaveForaneaModelo
{
    public required string Nombre { get; init; }

    public required TablaModelo Tabla { get; init; }

    public required ColumnaModelo Columna { get; init; }

    public required TablaModelo TablaDestino { get; init; }

    public required ColumnaModelo ColumnaDestino { get; init; }

    public AccionReferencial? EnBorrar { get; init; }

    public AccionReferencial? EnActualizar { get; init; }

    /// <summary>true si la tabla destino se dedujo del nombre de la columna (RolId → Rol).</summary>
    public bool Inferida { get; init; }

    /// <summary>1:1 si la columna origen es única o es toda la PK; si no, 1:N.</summary>
    public string Cardinalidad =>
        Columna.Unico || (Tabla.LlavePrimaria.Count == 1 && Tabla.LlavePrimaria[0] == Columna) ? "1:1" : "1:N";
}

/// <summary>Índice adicional declarado con INDICE.</summary>
public sealed class IndiceModelo
{
    public required string Nombre { get; init; }

    public required TablaModelo Tabla { get; init; }

    public List<ColumnaModelo> Columnas { get; } = new();

    public bool Unico { get; init; }
}

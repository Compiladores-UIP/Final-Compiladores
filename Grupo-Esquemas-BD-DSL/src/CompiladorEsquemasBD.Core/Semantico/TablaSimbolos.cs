using System.Text;

namespace CompiladorEsquemasBD.Core.Semantico;

public enum CategoriaSimbolo
{
    BaseDatos,
    Tabla,
    Columna,
    Indice
}

/// <summary>Entrada de la tabla de símbolos.</summary>
public sealed class Simbolo
{
    public required string Nombre { get; init; }

    /// <summary>Tipo SQL o nombre resuelto que tendrá en el script generado.</summary>
    public required string NombreGenerado { get; init; }

    public required CategoriaSimbolo Categoria { get; init; }

    public required string Tipo { get; init; }

    public required string Ambito { get; init; }

    public int Linea { get; init; }

    public int Columna { get; init; }

    /// <summary>Atributos semánticos: PK, NO_NULO, FK → Rol.Id, DEFECTO...</summary>
    public List<string> Atributos { get; } = new();

    public string AtributosTexto => string.Join(", ", Atributos);

    public string CategoriaTexto => Categoria switch
    {
        CategoriaSimbolo.BaseDatos => "Base de datos",
        CategoriaSimbolo.Tabla => "Tabla",
        CategoriaSimbolo.Columna => "Columna",
        _ => "Índice"
    };
}

/// <summary>
/// Ámbito (scope) de declaraciones. Las búsquedas no distinguen mayúsculas
/// porque SQL Server y MySQL tratan "Email" y "email" como la misma columna.
/// </summary>
public sealed class Ambito
{
    private readonly Dictionary<string, Simbolo> _porNombre = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Simbolo> _enOrden = new();

    public Ambito(string nombre, Ambito? padre)
    {
        Nombre = nombre;
        Padre = padre;
        Nivel = padre is null ? 0 : padre.Nivel + 1;
    }

    public string Nombre { get; }

    public Ambito? Padre { get; }

    public int Nivel { get; }

    public IReadOnlyList<Simbolo> Simbolos => _enOrden;

    /// <summary>Declara un símbolo. Devuelve false si ya existe en este ámbito.</summary>
    public bool Declarar(string clave, Simbolo simbolo)
    {
        if (!_porNombre.TryAdd(clave, simbolo)) return false;
        _enOrden.Add(simbolo);
        return true;
    }

    public Simbolo? BuscarLocal(string clave) => _porNombre.TryGetValue(clave, out var s) ? s : null;

    /// <summary>Busca en este ámbito y luego en los ámbitos padre.</summary>
    public Simbolo? Buscar(string clave) => BuscarLocal(clave) ?? Padre?.Buscar(clave);
}

/// <summary>
/// Tabla de símbolos jerárquica: un ámbito global (base de datos, tablas e
/// índices) y un ámbito por tabla (columnas).
/// </summary>
public sealed class TablaSimbolos
{
    private readonly List<Ambito> _ambitos = new();

    public TablaSimbolos()
    {
        Global = new Ambito("global", null);
        _ambitos.Add(Global);
    }

    public Ambito Global { get; }

    public IReadOnlyList<Ambito> Ambitos => _ambitos;

    public Ambito AbrirAmbito(string nombre)
    {
        var ambito = new Ambito(nombre, Global);
        _ambitos.Add(ambito);
        return ambito;
    }

    public Ambito? ObtenerAmbito(string nombre) => _ambitos.FirstOrDefault(a => a.Nombre == nombre);

    public IEnumerable<Simbolo> Todos => _ambitos.SelectMany(a => a.Simbolos);

    public int Cantidad => _ambitos.Sum(a => a.Simbolos.Count);

    /// <summary>Tabla en texto con columnas alineadas (para consola y archivos).</summary>
    public string Imprimir()
    {
        var filas = Todos.Select(s => new[]
        {
            s.Nombre, s.CategoriaTexto, s.Tipo, s.Ambito, $"{s.Linea}:{s.Columna}", s.AtributosTexto
        }).ToList();
        var encabezado = new[] { "Nombre", "Categoría", "Tipo", "Ámbito", "Pos.", "Atributos" };
        var anchos = encabezado.Select((h, i) => Math.Max(h.Length, filas.Count == 0 ? 0 : filas.Max(f => f[i].Length))).ToArray();

        var sb = new StringBuilder();
        void Fila(string[] celdas) => sb.AppendLine(string.Join(" | ", celdas.Select((c, i) => c.PadRight(anchos[i]))).TrimEnd());
        Fila(encabezado);
        sb.AppendLine(string.Join("-+-", anchos.Select(a => new string('-', a))));
        foreach (var f in filas) Fila(f);
        return sb.ToString();
    }
}

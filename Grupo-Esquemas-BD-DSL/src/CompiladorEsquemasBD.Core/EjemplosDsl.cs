using System.Reflection;

namespace CompiladorEsquemasBD.Core;

/// <summary>Programa de ejemplo incrustado en el ensamblado (carpeta ejemplos/validos).</summary>
public sealed record EjemploDsl(string Nombre, string Titulo, string Codigo);

/// <summary>Acceso a los ejemplos válidos incrustados como recursos.</summary>
public static class EjemplosDsl
{
    private static readonly Lazy<IReadOnlyList<EjemploDsl>> Cache = new(Cargar);

    public static IReadOnlyList<EjemploDsl> Todos => Cache.Value;

    public static EjemploDsl? Buscar(string nombre) =>
        Todos.FirstOrDefault(e => string.Equals(e.Nombre, nombre, StringComparison.OrdinalIgnoreCase));

    private static IReadOnlyList<EjemploDsl> Cargar()
    {
        var ensamblado = typeof(EjemplosDsl).Assembly;
        var lista = new List<EjemploDsl>();
        foreach (var recurso in ensamblado.GetManifestResourceNames().Where(r => r.StartsWith("Ejemplos/")).OrderBy(r => r))
        {
            using var flujo = ensamblado.GetManifestResourceStream(recurso)!;
            using var lector = new StreamReader(flujo);
            var codigo = lector.ReadToEnd();
            var nombre = Path.GetFileNameWithoutExtension(recurso["Ejemplos/".Length..]);
            lista.Add(new EjemploDsl(nombre, Titulo(codigo, nombre), codigo));
        }

        return lista;
    }

    /// <summary>Usa la primera línea de comentario "// ..." como título.</summary>
    private static string Titulo(string codigo, string respaldo)
    {
        var primera = codigo.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("//"));
        return primera is null ? respaldo : primera.TrimStart('/').Trim();
    }
}

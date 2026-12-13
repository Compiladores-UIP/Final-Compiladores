using System.Text;

namespace CompiladorEsquemasBD.Core.Generacion;

/// <summary>Archivo producido por la fase de generación.</summary>
/// <param name="Ruta">Nombre del archivo dentro de la carpeta de salida (por ejemplo sqlserver.sql).</param>
/// <param name="Contenido">Texto del archivo.</param>
/// <param name="Lenguaje">Lenguaje para resaltado: sql, markdown, plaintext.</param>
/// <param name="Titulo">Nombre legible (SQL Server, MySQL...).</param>
public sealed record ArchivoGenerado(string Ruta, string Contenido, string Lenguaje, string Titulo)
{
    public int Lineas => Contenido.Count(c => c == '\n');
}

/// <summary>StringBuilder con manejo de sangría para emitir código legible.</summary>
internal sealed class EscritorCodigo
{
    private const string Sangria = "    ";
    private readonly StringBuilder _sb = new();
    private int _nivel;

    public EscritorCodigo Linea(string texto = "")
    {
        if (texto.Length > 0)
        {
            for (var i = 0; i < _nivel; i++) _sb.Append(Sangria);
            _sb.Append(texto);
        }

        _sb.Append('\n');
        return this;
    }

    public EscritorCodigo Sangrar()
    {
        _nivel++;
        return this;
    }

    public EscritorCodigo Desangrar()
    {
        _nivel--;
        return this;
    }

    /// <summary>Escribe una lista separada por comas, una entrada por línea.</summary>
    public EscritorCodigo Lista(IReadOnlyList<string> elementos)
    {
        for (var i = 0; i < elementos.Count; i++) Linea(elementos[i] + (i < elementos.Count - 1 ? "," : ""));
        return this;
    }

    public override string ToString() => _sb.ToString();
}

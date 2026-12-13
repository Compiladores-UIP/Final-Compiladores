using System.Text;
using CompiladorEsquemasBD.Core.AST;
using CompiladorEsquemasBD.Core.Modelo;

namespace CompiladorEsquemasBD.Core.Generacion;

/// <summary>
/// Genera los artefactos de documentación del esquema: diagrama
/// entidad-relación en Mermaid, diccionario de datos y README.
/// </summary>
public static class GeneradorDocumentacion
{
    /// <summary>Diagrama entidad-relación en sintaxis Mermaid (erDiagram).</summary>
    public static ArchivoGenerado DiagramaEr(ModeloEsquema m)
    {
        var sb = new StringBuilder();
        sb.AppendLine("erDiagram");
        foreach (var fk in m.LlavesForaneas)
        {
            // Padre: exactamente uno (||) si la FK es obligatoria, cero o uno (|o) si admite NULL.
            var padre = fk.Columna.Nulable ? "|o" : "||";
            var hijo = fk.Cardinalidad == "1:1" ? "o|" : "o{";
            sb.AppendLine($"    {fk.TablaDestino.Nombre} {padre}--{hijo} {fk.Tabla.Nombre} : \"{fk.Columna.Nombre}\"");
        }

        foreach (var t in m.Tablas)
        {
            sb.AppendLine($"    {t.Nombre} {{");
            foreach (var c in t.Columnas)
            {
                var claves = new List<string>();
                if (c.EsPk) claves.Add("PK");
                if (t.LlavesForaneas.Any(f => f.Columna == c)) claves.Add("FK");
                if (c.Unico) claves.Add("UK");
                var nota = c.NoNulo && !c.EsPk ? " \"NO NULO\"" : "";
                sb.AppendLine($"        {c.Tipo.Dsl} {c.Nombre}{(claves.Count > 0 ? " " + string.Join(", ", claves) : "")}{nota}");
            }
            sb.AppendLine("    }");
        }

        return new ArchivoGenerado("diagrama_er.mmd", sb.ToString(), "plaintext", "Diagrama ER (Mermaid)");
    }

    /// <summary>Diccionario de datos en Markdown: una tabla por cada tabla del esquema.</summary>
    public static ArchivoGenerado Diccionario(ModeloEsquema m, GeneradorSql sql)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Diccionario de datos — {m.Nombre}");
        sb.AppendLine();
        if (m.Descripcion is not null) sb.AppendLine(m.Descripcion).AppendLine();
        sb.AppendLine($"Tablas: {m.Tablas.Count} · Relaciones: {m.LlavesForaneas.Count()} · Restricciones: {m.CantidadRestricciones} · Índices: {m.Indices.Count}");
        sb.AppendLine();

        foreach (var t in m.Tablas)
        {
            sb.AppendLine($"## {t.Nombre}{(t.EsTablaIntermedia ? " (tabla intermedia N:M)" : "")}");
            sb.AppendLine();
            sb.AppendLine($"| Columna | Tipo | {sql.NombreMotor} | Nulo | Clave | Defecto | Verificación |");
            sb.AppendLine("|---|---|---|---|---|---|---|");
            foreach (var c in t.Columnas)
            {
                var clave = new List<string>();
                if (c.EsPk) clave.Add(t.LlavePrimariaCompuesta ? "PK (compuesta)" : "PK");
                var fk = t.LlavesForaneas.FirstOrDefault(f => f.Columna == c);
                if (fk is not null) clave.Add($"FK → {fk.TablaDestino.Nombre}.{fk.ColumnaDestino.Nombre}");
                if (c.Unico) clave.Add("UNICO");
                if (c.Autoincremento) clave.Add("AUTOINCREMENTO");
                sb.AppendLine($"| {c.Nombre} | {c.TipoDsl} | {sql.TipoSql(c)} | {(c.Nulable ? "Sí" : "No")} | {string.Join(", ", clave)} | " +
                              $"{(c.Defecto is null ? "" : c.Defecto.Texto)} | {(c.Verificar is null ? "" : c.Verificar.Texto)} |");
            }

            if (t.LlavesForaneas.Count > 0)
            {
                sb.AppendLine();
                foreach (var fk in t.LlavesForaneas)
                    sb.AppendLine($"- Relación {fk.Cardinalidad}: {fk.TablaDestino.Nombre} → {t.Nombre} por `{fk.Columna.Nombre}`" +
                                  (fk.EnBorrar is null ? "" : $", al borrar: {Accion(fk.EnBorrar.Value)}") +
                                  (fk.EnActualizar is null ? "" : $", al actualizar: {Accion(fk.EnActualizar.Value)}"));
            }

            foreach (var u in t.Unicos.Where(u => u.Count > 1))
                sb.AppendLine($"- Única compuesta: ({string.Join(", ", u.Select(c => c.Nombre))})");
            foreach (var i in m.Indices.Where(i => i.Tabla == t))
                sb.AppendLine($"- Índice{(i.Unico ? " único" : "")} `{i.Nombre}` ({string.Join(", ", i.Columnas.Select(c => c.Nombre))})");
            sb.AppendLine();
        }

        return new ArchivoGenerado("diccionario_datos.md", sb.ToString(), "markdown", "Diccionario de datos");
    }

    public static ArchivoGenerado Readme(ModeloEsquema m)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# {m.Nombre} — scripts generados");
        sb.AppendLine();
        sb.AppendLine(m.Descripcion ?? "Esquema generado por **CompiladorEsquemasBD** a partir de un archivo EsquemaDSL.");
        sb.AppendLine();
        sb.AppendLine("| Archivo | Motor | Cómo ejecutarlo |");
        sb.AppendLine("|---|---|---|");
        sb.AppendLine("| `sqlserver.sql` | SQL Server 2016+ | SSMS o Azure Data Studio, o `sqlcmd -i sqlserver.sql` |");
        sb.AppendLine("| `mysql.sql` | MySQL 8.0.16+ / MariaDB 10.5+ | `mysql -u root -p < mysql.sql` |");
        sb.AppendLine($"| `postgresql.sql` | PostgreSQL 12+ | `createdb {m.Nombre.ToLowerInvariant()}` y `psql -d {m.Nombre.ToLowerInvariant()} -f postgresql.sql` |");
        sb.AppendLine($"| `sqlite.sql` | SQLite 3 | `sqlite3 {m.Nombre.ToLowerInvariant()}.db < sqlite.sql` |");
        sb.AppendLine("| `diagrama_er.mmd` | — | Diagrama entidad-relación (Mermaid; se ve en GitHub o en mermaid.live) |");
        sb.AppendLine("| `diccionario_datos.md` | — | Diccionario de datos |");
        sb.AppendLine();
        sb.AppendLine($"Orden de creación: {string.Join(" → ", m.OrdenCreacion.Select(t => t.Nombre))}.");
        return new ArchivoGenerado("README.md", sb.ToString(), "markdown", "README");
    }

    private static string Accion(AccionReferencial a) => a switch
    {
        AccionReferencial.Cascada => "en cascada",
        AccionReferencial.Nulo => "poner en NULL",
        _ => "restringir"
    };
}

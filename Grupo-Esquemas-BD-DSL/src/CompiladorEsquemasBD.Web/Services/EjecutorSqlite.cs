using System.Diagnostics;
using Microsoft.Data.Sqlite;

namespace CompiladorEsquemasBD.Web.Services;

/// <summary>Tabla encontrada en la base de datos creada al ejecutar el script.</summary>
public sealed record TablaCreada(string Nombre, int Columnas, int LlavesForaneas, int Indices, string Referencias);

/// <summary>Resultado de la fase de ejecución.</summary>
public sealed record ResultadoEjecucion(bool Exitosa, string? Error, IReadOnlyList<TablaCreada> Tablas, double DuracionMs)
{
    public int TotalLlavesForaneas => Tablas.Sum(t => t.LlavesForaneas);
}

/// <summary>
/// FASE 5 — Ejecución y prueba de la salida.
/// Ejecuta el script SQLite generado en una base de datos en memoria y lee el
/// catálogo (sqlite_master y PRAGMA) para comprobar que las tablas, columnas,
/// llaves foráneas e índices realmente se crearon.
/// </summary>
public class EjecutorSqlite
{
    public ResultadoEjecucion Ejecutar(string script)
    {
        var reloj = Stopwatch.StartNew();
        var tablas = new List<TablaCreada>();
        try
        {
            using var conexion = new SqliteConnection("Data Source=:memory:");
            conexion.Open();
            using var comando = conexion.CreateCommand();
            comando.CommandText = script;
            comando.ExecuteNonQuery();

            var nombres = new List<string>();
            comando.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY rowid";
            using (var lector = comando.ExecuteReader())
                while (lector.Read()) nombres.Add(lector.GetString(0));

            foreach (var nombre in nombres)
            {
                var literal = nombre.Replace("'", "''");
                comando.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('{literal}')";
                var columnas = Convert.ToInt32(comando.ExecuteScalar());

                var destinos = new List<string>();
                comando.CommandText = $"SELECT \"from\", \"table\", \"to\" FROM pragma_foreign_key_list('{literal}')";
                using (var lector = comando.ExecuteReader())
                    while (lector.Read()) destinos.Add($"{lector.GetString(0)} → {lector.GetString(1)}.{lector.GetString(2)}");

                comando.CommandText = $"SELECT COUNT(*) FROM pragma_index_list('{literal}')";
                var indices = Convert.ToInt32(comando.ExecuteScalar());

                tablas.Add(new TablaCreada(nombre, columnas, destinos.Count, indices, string.Join(", ", destinos)));
            }

            return new ResultadoEjecucion(true, null, tablas, reloj.Elapsed.TotalMilliseconds);
        }
        catch (SqliteException ex)
        {
            return new ResultadoEjecucion(false, ex.Message, tablas, reloj.Elapsed.TotalMilliseconds);
        }
    }
}

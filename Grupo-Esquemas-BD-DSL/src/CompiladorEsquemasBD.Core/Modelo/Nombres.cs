using System.Security.Cryptography;
using System.Text;

namespace CompiladorEsquemasBD.Core.Modelo;

/// <summary>Convenciones de nombres para restricciones y validaciones de identificadores SQL.</summary>
public static class Nombres
{
    /// <summary>Límite de longitud común a los cuatro motores (PostgreSQL trunca a 63).</summary>
    public const int LongitudMaxima = 63;

    /// <summary>
    /// Palabras reservadas habituales en SQL Server, MySQL y PostgreSQL. Se pueden
    /// usar como nombres porque el generador delimita todos los identificadores,
    /// pero el compilador emite una advertencia.
    /// </summary>
    public static readonly IReadOnlySet<string> ReservadasSql = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "ADD", "ALL", "ALTER", "AND", "ANY", "AS", "ASC", "BETWEEN", "BY", "CASCADE", "CASE", "CHECK", "COLUMN",
        "CONSTRAINT", "CREATE", "CROSS", "CURRENT", "DATABASE", "DATE", "DEFAULT", "DELETE", "DESC", "DISTINCT",
        "DROP", "ELSE", "END", "EXISTS", "FOREIGN", "FROM", "FULL", "FUNCTION", "GRANT", "GROUP", "HAVING", "IN",
        "INDEX", "INNER", "INSERT", "INTO", "IS", "JOIN", "KEY", "LEFT", "LIKE", "LIMIT", "NOT", "NULL", "OF",
        "OFFSET", "ON", "OR", "ORDER", "OUTER", "PRIMARY", "PROCEDURE", "REFERENCES", "RIGHT", "ROW", "ROWS",
        "SELECT", "SET", "TABLE", "THEN", "TIME", "TIMESTAMP", "TO", "TOP", "TRIGGER", "UNION", "UNIQUE",
        "UPDATE", "USER", "USING", "VALUES", "VIEW", "WHEN", "WHERE", "WITH", "RANK", "LEVEL", "COMMENT", "POSITION"
    };

    /// <summary>
    /// Nombre de restricción: PK_Usuario, FK_Usuario_Rol_RolId, UQ_Usuario_Email...
    /// Si supera 63 caracteres se recorta y se agrega un sufijo hash para que siga siendo único.
    /// </summary>
    public static string Restriccion(string prefijo, params string[] partes)
    {
        var nombre = prefijo + "_" + string.Join("_", partes);
        if (nombre.Length <= LongitudMaxima) return nombre;
        var hash = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(nombre)))[..8];
        return nombre[..(LongitudMaxima - 9)] + "_" + hash;
    }
}

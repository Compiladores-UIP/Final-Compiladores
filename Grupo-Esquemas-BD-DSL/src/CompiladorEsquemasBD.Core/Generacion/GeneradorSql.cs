using System.Globalization;
using CompiladorEsquemasBD.Core.AST;
using CompiladorEsquemasBD.Core.Modelo;
using CompiladorEsquemasBD.Core.Semantico;

namespace CompiladorEsquemasBD.Core.Generacion;

/// <summary>
/// Base de los generadores SQL (patrón «método plantilla»). Cada motor define
/// cómo delimita nombres, cómo traduce los tipos y literales y cómo escribe
/// el autoincremento; la estructura común (tablas, PK, UNIQUE, CHECK, FK e
/// índices) se arma aquí.
/// </summary>
public abstract class GeneradorSql
{
    public abstract MotorBd Motor { get; }

    public abstract string NombreMotor { get; }

    public abstract string Archivo { get; }

    /// <summary>Delimita un identificador: [Nombre], `Nombre` o "Nombre".</summary>
    public abstract string D(string identificador);

    public abstract string TipoSql(ColumnaModelo c);

    protected abstract string Booleano(bool valor);

    protected abstract string Ahora(ColumnaModelo c);

    protected virtual string Cadena(string valor) => "'" + valor.Replace("'", "''") + "'";

    public ArchivoGenerado Generar(ModeloEsquema modelo) =>
        new(Archivo, GenerarScript(modelo), "sql", NombreMotor);

    protected abstract string GenerarScript(ModeloEsquema modelo);

    // ------------------------------------------------------------------
    // Piezas comunes
    // ------------------------------------------------------------------

    private protected void Encabezado(EscritorCodigo w, ModeloEsquema m, string comentario = "--")
    {
        w.Linea($"{comentario} =====================================================================");
        w.Linea($"{comentario} Script {NombreMotor} generado por CompiladorEsquemasBD (EsquemaDSL)");
        w.Linea($"{comentario} Base de datos: {m.Nombre}" + (m.Descripcion is null ? "" : $" — {m.Descripcion}"));
        w.Linea($"{comentario} Tablas: {m.Tablas.Count} · Relaciones: {m.LlavesForaneas.Count()} · Índices: {m.Indices.Count}");
        w.Linea($"{comentario} Orden de creación: {string.Join(", ", m.OrdenCreacion.Select(t => t.Nombre))}");
        w.Linea($"{comentario} =====================================================================");
    }

    /// <summary>Valor SQL de un literal del lenguaje.</summary>
    public string Literal(ValorNodo v, ColumnaModelo c) => v.Tipo switch
    {
        TipoValor.Numero => v.Numero.ToString(CultureInfo.InvariantCulture),
        TipoValor.Cadena => Cadena(v.Cadena),
        TipoValor.Booleano => Booleano(v.Booleano),
        TipoValor.Ahora => Ahora(c),
        _ => "NULL"
    };

    /// <summary>Expresión CHECK: [Edad] &gt;= 18, [Precio] BETWEEN 0 AND 100, [Estado] IN ('A', 'B').</summary>
    public string Condicion(ColumnaModelo c, CondicionNodo condicion) => condicion.Tipo switch
    {
        TipoCondicion.Comparacion => $"{D(c.Nombre)} {condicion.Operador} {Literal(condicion.Valores[0], c)}",
        TipoCondicion.Entre => $"{D(c.Nombre)} BETWEEN {Literal(condicion.Valores[0], c)} AND {Literal(condicion.Valores[1], c)}",
        _ => $"{D(c.Nombre)} IN ({string.Join(", ", condicion.Valores.Select(v => Literal(v, c)))})"
    };

    protected virtual string Accion(AccionReferencial accion) => accion switch
    {
        AccionReferencial.Cascada => "CASCADE",
        AccionReferencial.Nulo => "SET NULL",
        _ => "RESTRICT"
    };

    protected string Lista(IEnumerable<ColumnaModelo> columnas) => string.Join(", ", columnas.Select(c => D(c.Nombre)));

    protected string ClausulaFk(LlaveForaneaModelo fk)
    {
        var texto = $"FOREIGN KEY ({D(fk.Columna.Nombre)}) REFERENCES {D(fk.TablaDestino.Nombre)} ({D(fk.ColumnaDestino.Nombre)})";
        if (fk.EnBorrar is { } borrar) texto += $" ON DELETE {AccionFk(fk, borrar)}";
        if (fk.EnActualizar is { } actualizar) texto += $" ON UPDATE {AccionFk(fk, actualizar)}";
        return texto;
    }

    protected virtual string AccionFk(LlaveForaneaModelo fk, AccionReferencial accion) => Accion(accion);

    /// <summary>Restricciones de tabla comunes: PK, UNIQUE y CHECK (con nombre).</summary>
    protected List<string> RestriccionesDeTabla(TablaModelo t, bool incluirPk = true, bool incluirUnicosNulables = true)
    {
        var lista = new List<string>();
        if (incluirPk) lista.Add($"CONSTRAINT {D(t.NombrePk)} PRIMARY KEY ({Lista(t.LlavePrimaria)})");
        foreach (var u in t.Unicos)
        {
            if (!incluirUnicosNulables && u.Count == 1 && u[0].Nulable) continue;
            lista.Add($"CONSTRAINT {D(Nombres.Restriccion("UQ", t.Nombre, string.Join("_", u.Select(c => c.Nombre))))} UNIQUE ({Lista(u)})");
        }
        foreach (var c in t.Columnas.Where(c => c.Verificar is not null))
            lista.Add($"CONSTRAINT {D(Nombres.Restriccion("CK", t.Nombre, c.Nombre))} CHECK ({Condicion(c, c.Verificar!)})");
        return lista;
    }

    protected static string Num(int? valor) => (valor ?? 0).ToString(CultureInfo.InvariantCulture);
}

// ======================================================================
// SQL Server (T-SQL)
// ======================================================================

public sealed class GeneradorSqlServer : GeneradorSql
{
    public override MotorBd Motor => MotorBd.SqlServer;

    public override string NombreMotor => "SQL Server";

    public override string Archivo => "sqlserver.sql";

    public override string D(string id) => "[" + id.Replace("]", "]]") + "]";

    public override string TipoSql(ColumnaModelo c) => c.Tipo.Dsl switch
    {
        "ENTERO" => "INT",
        "ENTERO_LARGO" => "BIGINT",
        "DECIMAL" => $"DECIMAL({Num(c.Precision)}, {Num(c.Escala)})",
        "REAL" => "FLOAT",
        "TEXTO" => $"NVARCHAR({Num(c.Longitud)})",
        "TEXTO_LARGO" => "NVARCHAR(MAX)",
        "CARACTER" => $"NCHAR({Num(c.Longitud)})",
        "BOOLEANO" => "BIT",
        "FECHA" => "DATE",
        "FECHAHORA" => "DATETIME2",
        _ => "UNIQUEIDENTIFIER"
    };

    protected override string Booleano(bool valor) => valor ? "1" : "0";

    protected override string Ahora(ColumnaModelo c) => c.Tipo.Dsl == "FECHA" ? "CAST(GETDATE() AS DATE)" : "SYSDATETIME()";

    protected override string Cadena(string valor) => "N'" + valor.Replace("'", "''") + "'";

    // SQL Server no tiene RESTRICT: NO ACTION produce el mismo efecto.
    protected override string Accion(AccionReferencial accion) => accion switch
    {
        AccionReferencial.Cascada => "CASCADE",
        AccionReferencial.Nulo => "SET NULL",
        _ => "NO ACTION"
    };

    // SQL Server rechaza CASCADE / SET NULL en una autorreferencia (error 1785).
    protected override string AccionFk(LlaveForaneaModelo fk, AccionReferencial accion) =>
        fk.Tabla == fk.TablaDestino ? "NO ACTION" : Accion(accion);

    protected override string GenerarScript(ModeloEsquema m)
    {
        var w = new EscritorCodigo();
        Encabezado(w, m);
        w.Linea();
        w.Linea($"IF DB_ID(N'{m.Nombre}') IS NULL");
        w.Linea($"    CREATE DATABASE {D(m.Nombre)};");
        w.Linea("GO");
        w.Linea($"USE {D(m.Nombre)};");
        w.Linea("GO");

        foreach (var t in m.OrdenCreacion)
        {
            w.Linea();
            w.Linea($"-- Tabla {t.Nombre} (línea {t.Linea})");
            w.Linea($"IF OBJECT_ID(N'dbo.{t.Nombre}', N'U') IS NULL");
            w.Linea($"CREATE TABLE dbo.{D(t.Nombre)} (");
            w.Sangrar();
            var definiciones = t.Columnas.Select(c => Columna(t, c)).ToList();
            definiciones.AddRange(RestriccionesDeTabla(t, incluirUnicosNulables: false));
            w.Lista(definiciones);
            w.Desangrar();
            w.Linea(");");
            w.Linea("GO");

            // UNIQUE en columna opcional: índice filtrado para admitir varios NULL (como MySQL y PostgreSQL).
            foreach (var c in t.Unicos.Where(u => u.Count == 1 && u[0].Nulable).Select(u => u[0]))
            {
                var nombre = Nombres.Restriccion("UQ", t.Nombre, c.Nombre);
                w.Linea($"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'{nombre}')");
                w.Linea($"    CREATE UNIQUE INDEX {D(nombre)} ON dbo.{D(t.Nombre)} ({D(c.Nombre)}) WHERE {D(c.Nombre)} IS NOT NULL;");
                w.Linea("GO");
            }
        }

        var fks = m.LlavesForaneas.ToList();
        if (fks.Count > 0)
        {
            w.Linea();
            w.Linea("-- Llaves foráneas (relaciones)");
            foreach (var fk in fks)
            {
                if (fk.Tabla == fk.TablaDestino && (fk.EnBorrar ?? fk.EnActualizar) is AccionReferencial.Cascada or AccionReferencial.Nulo)
                    w.Linea("-- SQL Server no permite CASCADE ni SET NULL en una autorreferencia: se usa NO ACTION.");
                w.Linea($"IF OBJECT_ID(N'dbo.{fk.Nombre}', N'F') IS NULL");
                w.Linea($"    ALTER TABLE dbo.{D(fk.Tabla.Nombre)} ADD CONSTRAINT {D(fk.Nombre)}");
                w.Linea($"        {ClausulaFk(fk)};");
                w.Linea("GO");
            }
        }

        if (m.Indices.Count > 0)
        {
            w.Linea();
            w.Linea("-- Índices");
            foreach (var i in m.Indices)
            {
                w.Linea($"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'{i.Nombre}' AND object_id = OBJECT_ID(N'dbo.{i.Tabla.Nombre}'))");
                w.Linea($"    CREATE {(i.Unico ? "UNIQUE " : "")}INDEX {D(i.Nombre)} ON dbo.{D(i.Tabla.Nombre)} ({Lista(i.Columnas)});");
                w.Linea("GO");
            }
        }

        return w.ToString();
    }

    private string Columna(TablaModelo t, ColumnaModelo c)
    {
        var texto = $"{D(c.Nombre)} {TipoSql(c)}";
        if (c.Autoincremento) texto += " IDENTITY(1,1)";
        texto += c.Nulable ? " NULL" : " NOT NULL";
        if (c.Defecto is not null)
            texto += $" CONSTRAINT {D(Nombres.Restriccion("DF", t.Nombre, c.Nombre))} DEFAULT ({Literal(c.Defecto, c)})";
        return texto;
    }
}

// ======================================================================
// MySQL 8
// ======================================================================

public sealed class GeneradorMySql : GeneradorSql
{
    public override MotorBd Motor => MotorBd.MySql;

    public override string NombreMotor => "MySQL";

    public override string Archivo => "mysql.sql";

    public override string D(string id) => "`" + id.Replace("`", "``") + "`";

    public override string TipoSql(ColumnaModelo c) => c.Tipo.Dsl switch
    {
        "ENTERO" => "INT",
        "ENTERO_LARGO" => "BIGINT",
        "DECIMAL" => $"DECIMAL({Num(c.Precision)}, {Num(c.Escala)})",
        "REAL" => "DOUBLE",
        "TEXTO" => $"VARCHAR({Num(c.Longitud)})",
        "TEXTO_LARGO" => "LONGTEXT",
        "CARACTER" => $"CHAR({Num(c.Longitud)})",
        "BOOLEANO" => "BOOLEAN",
        "FECHA" => "DATE",
        "FECHAHORA" => "DATETIME",
        _ => "CHAR(36)"
    };

    protected override string Booleano(bool valor) => valor ? "TRUE" : "FALSE";

    protected override string Ahora(ColumnaModelo c) => c.Tipo.Dsl == "FECHA" ? "(CURRENT_DATE)" : "CURRENT_TIMESTAMP";

    protected override string Cadena(string valor) => "'" + valor.Replace("\\", "\\\\").Replace("'", "''") + "'";

    protected override string GenerarScript(ModeloEsquema m)
    {
        var w = new EscritorCodigo();
        Encabezado(w, m);
        w.Linea();
        w.Linea($"CREATE DATABASE IF NOT EXISTS {D(m.Nombre)} CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;");
        w.Linea($"USE {D(m.Nombre)};");
        w.Linea();
        w.Linea("-- Permite crear las llaves foráneas sin importar el orden de las tablas.");
        w.Linea("SET FOREIGN_KEY_CHECKS = 0;");

        foreach (var t in m.OrdenCreacion)
        {
            w.Linea();
            w.Linea($"-- Tabla {t.Nombre} (línea {t.Linea})");
            w.Linea($"CREATE TABLE IF NOT EXISTS {D(t.Nombre)} (");
            w.Sangrar();
            var definiciones = t.Columnas.Select(Columna).ToList();
            definiciones.AddRange(RestriccionesDeTabla(t));
            definiciones.AddRange(t.LlavesForaneas.Select(fk => $"CONSTRAINT {D(fk.Nombre)} {ClausulaFk(fk)}"));
            definiciones.AddRange(m.Indices.Where(i => i.Tabla == t)
                .Select(i => $"{(i.Unico ? "UNIQUE " : "")}INDEX {D(i.Nombre)} ({Lista(i.Columnas)})"));
            w.Lista(definiciones);
            w.Desangrar();
            w.Linea(") ENGINE = InnoDB;");
        }

        w.Linea();
        w.Linea("SET FOREIGN_KEY_CHECKS = 1;");
        return w.ToString();
    }

    private string Columna(ColumnaModelo c)
    {
        var texto = $"{D(c.Nombre)} {TipoSql(c)}";
        texto += c.Nulable ? " NULL" : " NOT NULL";
        if (c.Autoincremento) texto += " AUTO_INCREMENT";
        if (c.Defecto is not null)
        {
            var valor = Literal(c.Defecto, c);
            // MySQL 8 exige paréntesis para valores por defecto en columnas LONGTEXT.
            texto += c.Tipo.Dsl == "TEXTO_LARGO" && c.Defecto.Tipo != TipoValor.Nulo ? $" DEFAULT ({valor})" : $" DEFAULT {valor}";
        }
        return texto;
    }
}

// ======================================================================
// PostgreSQL
// ======================================================================

public sealed class GeneradorPostgreSql : GeneradorSql
{
    public override MotorBd Motor => MotorBd.PostgreSql;

    public override string NombreMotor => "PostgreSQL";

    public override string Archivo => "postgresql.sql";

    public override string D(string id) => "\"" + id.Replace("\"", "\"\"") + "\"";

    public override string TipoSql(ColumnaModelo c) => c.Tipo.Dsl switch
    {
        "ENTERO" => "INTEGER",
        "ENTERO_LARGO" => "BIGINT",
        "DECIMAL" => $"NUMERIC({Num(c.Precision)}, {Num(c.Escala)})",
        "REAL" => "DOUBLE PRECISION",
        "TEXTO" => $"VARCHAR({Num(c.Longitud)})",
        "TEXTO_LARGO" => "TEXT",
        "CARACTER" => $"CHAR({Num(c.Longitud)})",
        "BOOLEANO" => "BOOLEAN",
        "FECHA" => "DATE",
        "FECHAHORA" => "TIMESTAMP",
        _ => "UUID"
    };

    protected override string Booleano(bool valor) => valor ? "TRUE" : "FALSE";

    protected override string Ahora(ColumnaModelo c) => c.Tipo.Dsl == "FECHA" ? "CURRENT_DATE" : "CURRENT_TIMESTAMP";

    protected override string GenerarScript(ModeloEsquema m)
    {
        var w = new EscritorCodigo();
        Encabezado(w, m);
        w.Linea();
        w.Linea("-- PostgreSQL no permite CREATE DATABASE dentro de un script transaccional.");
        w.Linea($"-- Ejecute una vez:  CREATE DATABASE {D(m.Nombre.ToLowerInvariant())};  y conéctese a ella antes de correr este script.");

        foreach (var t in m.OrdenCreacion)
        {
            w.Linea();
            w.Linea($"-- Tabla {t.Nombre} (línea {t.Linea})");
            w.Linea($"CREATE TABLE IF NOT EXISTS {D(t.Nombre)} (");
            w.Sangrar();
            var definiciones = t.Columnas.Select(Columna).ToList();
            definiciones.AddRange(RestriccionesDeTabla(t));
            w.Lista(definiciones);
            w.Desangrar();
            w.Linea(");");
        }

        var fks = m.LlavesForaneas.ToList();
        if (fks.Count > 0)
        {
            w.Linea();
            w.Linea("-- Llaves foráneas (relaciones); el bloque DO evita errores si ya existen.");
            foreach (var fk in fks)
            {
                w.Linea("DO $$ BEGIN");
                w.Linea($"    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = '{fk.Nombre}') THEN");
                w.Linea($"        ALTER TABLE {D(fk.Tabla.Nombre)} ADD CONSTRAINT {D(fk.Nombre)}");
                w.Linea($"            {ClausulaFk(fk)};");
                w.Linea("    END IF;");
                w.Linea("END $$;");
            }
        }

        if (m.Indices.Count > 0)
        {
            w.Linea();
            w.Linea("-- Índices");
            foreach (var i in m.Indices)
                w.Linea($"CREATE {(i.Unico ? "UNIQUE " : "")}INDEX IF NOT EXISTS {D(i.Nombre)} ON {D(i.Tabla.Nombre)} ({Lista(i.Columnas)});");
        }

        return w.ToString();
    }

    private string Columna(ColumnaModelo c)
    {
        var texto = $"{D(c.Nombre)} {TipoSql(c)}";
        if (c.Autoincremento) texto += " GENERATED BY DEFAULT AS IDENTITY";
        texto += c.Nulable ? " NULL" : " NOT NULL";
        if (c.Defecto is not null) texto += $" DEFAULT {Literal(c.Defecto, c)}";
        return texto;
    }
}

// ======================================================================
// SQLite (se usa también para ejecutar y validar el script en la aplicación)
// ======================================================================

public sealed class GeneradorSqlite : GeneradorSql
{
    public override MotorBd Motor => MotorBd.Sqlite;

    public override string NombreMotor => "SQLite";

    public override string Archivo => "sqlite.sql";

    public override string D(string id) => "\"" + id.Replace("\"", "\"\"") + "\"";

    public override string TipoSql(ColumnaModelo c) => c.Tipo.Dsl switch
    {
        "ENTERO" or "ENTERO_LARGO" or "BOOLEANO" => "INTEGER",
        "DECIMAL" => $"DECIMAL({Num(c.Precision)}, {Num(c.Escala)})",
        "REAL" => "REAL",
        "TEXTO" => $"VARCHAR({Num(c.Longitud)})",
        "CARACTER" => $"CHAR({Num(c.Longitud)})",
        _ => "TEXT"
    };

    protected override string Booleano(bool valor) => valor ? "1" : "0";

    protected override string Ahora(ColumnaModelo c) => c.Tipo.Dsl == "FECHA" ? "CURRENT_DATE" : "CURRENT_TIMESTAMP";

    protected override string GenerarScript(ModeloEsquema m)
    {
        var w = new EscritorCodigo();
        Encabezado(w, m);
        w.Linea();
        w.Linea("PRAGMA foreign_keys = ON;");

        foreach (var t in m.OrdenCreacion)
        {
            w.Linea();
            w.Linea($"-- Tabla {t.Nombre} (línea {t.Linea})");
            w.Linea($"CREATE TABLE IF NOT EXISTS {D(t.Nombre)} (");
            w.Sangrar();
            // SQLite solo admite autoincremento como "INTEGER PRIMARY KEY AUTOINCREMENT" en la propia columna.
            var pkEnLinea = t.LlavePrimaria.Count == 1 && t.LlavePrimaria[0].Autoincremento;
            var definiciones = t.Columnas.Select(c => Columna(c, pkEnLinea)).ToList();
            definiciones.AddRange(RestriccionesDeTabla(t, incluirPk: !pkEnLinea));
            foreach (var c in t.Columnas.Where(c => c.Tipo.Dsl == "BOOLEANO"))
                definiciones.Add($"CONSTRAINT {D(Nombres.Restriccion("CK", t.Nombre, c.Nombre, "Booleano"))} CHECK ({D(c.Nombre)} IN (0, 1))");
            // SQLite no tiene ALTER TABLE ADD CONSTRAINT: las FK van dentro de la tabla (admite referencias hacia adelante).
            definiciones.AddRange(t.LlavesForaneas.Select(fk => $"CONSTRAINT {D(fk.Nombre)} {ClausulaFk(fk)}"));
            w.Lista(definiciones);
            w.Desangrar();
            w.Linea(");");
        }

        if (m.Indices.Count > 0)
        {
            w.Linea();
            w.Linea("-- Índices");
            foreach (var i in m.Indices)
                w.Linea($"CREATE {(i.Unico ? "UNIQUE " : "")}INDEX IF NOT EXISTS {D(i.Nombre)} ON {D(i.Tabla.Nombre)} ({Lista(i.Columnas)});");
        }

        return w.ToString();
    }

    private string Columna(ColumnaModelo c, bool pkEnLinea)
    {
        if (pkEnLinea && c.Autoincremento) return $"{D(c.Nombre)} INTEGER PRIMARY KEY AUTOINCREMENT";
        var texto = $"{D(c.Nombre)} {TipoSql(c)}";
        texto += c.Nulable ? " NULL" : " NOT NULL";
        if (c.Defecto is not null) texto += $" DEFAULT {(c.Defecto.Tipo == TipoValor.Ahora ? "(" + Literal(c.Defecto, c) + ")" : Literal(c.Defecto, c))}";
        return texto;
    }
}

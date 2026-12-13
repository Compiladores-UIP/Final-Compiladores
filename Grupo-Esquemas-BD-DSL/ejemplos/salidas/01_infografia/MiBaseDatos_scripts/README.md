# MiBaseDatos — scripts generados

Esquema generado por **CompiladorEsquemasBD** a partir de un archivo EsquemaDSL.

| Archivo | Motor | Cómo ejecutarlo |
|---|---|---|
| `sqlserver.sql` | SQL Server 2016+ | SSMS o Azure Data Studio, o `sqlcmd -i sqlserver.sql` |
| `mysql.sql` | MySQL 8.0.16+ / MariaDB 10.5+ | `mysql -u root -p < mysql.sql` |
| `postgresql.sql` | PostgreSQL 12+ | `createdb mibasedatos` y `psql -d mibasedatos -f postgresql.sql` |
| `sqlite.sql` | SQLite 3 | `sqlite3 mibasedatos.db < sqlite.sql` |
| `diagrama_er.mmd` | — | Diagrama entidad-relación (Mermaid; se ve en GitHub o en mermaid.live) |
| `diccionario_datos.md` | — | Diccionario de datos |

Orden de creación: Rol → Usuario.

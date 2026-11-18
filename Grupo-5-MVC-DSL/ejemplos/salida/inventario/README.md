# Aplicación inventario

Salida autónoma del generador MVC-DSL. Incluye modelos, controladores, formularios, vistas y una migración inicial. `manifiesto.json` registra la huella de cada archivo entregado.

## Preparación en PowerShell

Requiere Python 3.12, una base de demostración vacía en SQL Server y un controlador ODBC de Microsoft. Este ejemplo usa autenticación integrada con el controlador 17. Sustituya el servidor y el nombre de base, y ajuste el controlador a la instalación.

```powershell
py -3.12 -m venv .venv
$python = '.\.venv\Scripts\python.exe'
& $python -m pip install -r requirements.txt
$env:MVC_DATABASE_URL = 'mssql+pyodbc://@localhost/MvcDslDemo?driver=ODBC+Driver+17+for+SQL+Server&Trusted_Connection=yes'
$env:MVC_SECRET_KEY = (& $python -c "import secrets; print(secrets.token_hex(32))")
# Si la identidad de ejecución no tiene permiso DDL, configure también MVC_MIGRATION_DATABASE_URL.
& $python -m alembic upgrade head
& $python -m flask --app app_mvc:create_app usuario-crear demo_admin --rol administrador
& $python -m flask --app app_mvc:create_app usuario-crear demo_operador --rol operador
& $python -m flask --app app_mvc:create_app run --port 5001
```

Abra `http://127.0.0.1:5001` e inicie sesión con una cuenta creada. El comando pide la contraseña sin mostrarla. El administrador puede eliminar mediante confirmación y el operador puede consultar, crear y editar.

`python -m alembic upgrade head --sql` imprime el SQL correspondiente al dialecto configurado. Para una prueba desechable en SQLite, use `sqlite:///demo.sqlite3` en `MVC_DATABASE_URL`, quite la variable de migración si estaba configurada y repita la secuencia desde `upgrade head`.

Genere otra salida y use una base de demostración nueva si cambia el esquema. La migración inicial crea el esquema de esta compilación.

## Entidades

- **Producto** en `/producto/` y tabla `producto`.
- **Categoria** en `/categoria/` y tabla `categoria`.

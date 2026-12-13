using System.Globalization;
using CompiladorEsquemasBD.Core.AST;
using CompiladorEsquemasBD.Core.Errores;
using CompiladorEsquemasBD.Core.Modelo;

namespace CompiladorEsquemasBD.Core.Semantico;

/// <summary>
/// FASE 3 — Análisis semántico.
/// Recorre el AST en tres pasadas:
///   1) declara la base de datos y todas las tablas en el ámbito global (permite FK hacia adelante);
///   2) por tabla: declara columnas y verifica tipos, parámetros, restricciones y llave primaria;
///   3) resuelve las llaves foráneas (tabla y columna destino, tipos) y valida los índices.
/// Al final detecta dependencias circulares, llena la tabla de símbolos y, si no hay
/// errores, construye la representación intermedia (ModeloEsquema).
/// </summary>
public sealed class AnalizadorSemantico
{
    /// <summary>Longitud máxima de un texto que forma parte de una PK, un UNICO o un índice.</summary>
    public const int LongitudMaximaClave = 450;

    private readonly ListaDiagnosticos _diagnosticos;
    private string _nombreBd = "MiBaseDatos";
    private string? _descripcion;
    private MotorBd _motor = MotorBd.SqlServer;

    /// <summary>Información de trabajo de cada columna.</summary>
    private sealed class InfoColumna
    {
        public required ColumnaNodo Nodo { get; init; }
        public InfoTipo? Tipo { get; init; }
        public int? Longitud { get; set; }
        public int? Precision { get; set; }
        public int? Escala { get; set; }
        public required Simbolo Simbolo { get; init; }
    }

    /// <summary>Llave foránea resuelta en la pasada 3.</summary>
    private sealed record FkResuelta(InfoColumna Columna, InfoTabla Destino, InfoColumna ColumnaDestino, bool Inferida);

    /// <summary>Información de trabajo de cada tabla.</summary>
    private sealed class InfoTabla
    {
        public required TablaNodo Nodo { get; init; }
        public Ambito? Ambito { get; set; }
        public bool Descartada { get; set; }
        public List<InfoColumna> Columnas { get; } = new();
        public List<InfoColumna> Pk { get; } = new();
        public List<List<InfoColumna>> Unicos { get; } = new();
        public List<FkResuelta> Fks { get; } = new();

        public InfoColumna? Buscar(string nombre) =>
            Columnas.FirstOrDefault(c => string.Equals(c.Nodo.Nombre, nombre, StringComparison.OrdinalIgnoreCase));

        /// <summary>¿La columna tiene restricción de unicidad simple (PK de una columna o UNICO)?</summary>
        public bool EsClaveCandidata(InfoColumna c) =>
            (Pk.Count == 1 && Pk[0] == c) || Unicos.Any(u => u.Count == 1 && u[0] == c);
    }

    public AnalizadorSemantico(ListaDiagnosticos diagnosticos) => _diagnosticos = diagnosticos;

    public TablaSimbolos Tabla { get; } = new();

    /// <summary>Analiza el programa. Devuelve el modelo intermedio o null si hubo errores.</summary>
    public ModeloEsquema? Analizar(ProgramaNodo programa)
    {
        AnalizarBaseDatos(programa);

        if (programa.Tablas.Count == 0)
            Error(CatalogoErrores.ProgramaSinTablas, "El programa no define ninguna TABLA.", 1, 1,
                "Declare al menos una: TABLA Cliente { Id: ENTERO PK }");

        var tablas = DeclararTablas(programa);
        var validas = tablas.Where(t => !t.Descartada).ToList();
        var mapa = validas.ToDictionary(t => t.Nodo.Nombre, StringComparer.OrdinalIgnoreCase);

        foreach (var tabla in validas) AnalizarColumnas(tabla);
        foreach (var tabla in validas) ResolverLlavesForaneas(tabla, mapa);
        var indices = AnalizarIndices(programa, mapa);

        if (_diagnosticos.TieneErrores) return null;
        return ConstruirModelo(validas, indices);
    }

    // ==================================================================
    // Pasada 1: base de datos y declaración de tablas
    // ==================================================================

    private void AnalizarBaseDatos(ProgramaNodo programa)
    {
        var bd = programa.BaseDatos;
        if (bd is null)
        {
            Advertencia(CatalogoErrores.SinDeclaracionBaseDatos,
                "No se declaró BASEDATOS; se usará el nombre 'MiBaseDatos'.", 1, 1,
                "Agregue al inicio: BASEDATOS Ventas { DESCRIPCION \"...\" }");
        }
        else
        {
            _nombreBd = bd.Nombre;
            ValidarNombre(bd.Nombre, "la base de datos", bd.Linea, bd.Columna);
            var vistas = new Dictionary<TipoOpcionBd, OpcionBdNodo>();
            foreach (var opcion in bd.Opciones)
            {
                if (!vistas.TryAdd(opcion.Tipo, opcion))
                {
                    Error(CatalogoErrores.OpcionBdDuplicada,
                        $"La opción {opcion.Tipo.ToString().ToUpperInvariant()} está repetida (ya aparece en la línea {vistas[opcion.Tipo].Linea}).",
                        opcion.Linea, opcion.Columna);
                    continue;
                }

                if (opcion.Tipo == TipoOpcionBd.Descripcion) _descripcion = opcion.Valor;
                else _motor = opcion.Valor switch
                {
                    "MYSQL" => MotorBd.MySql,
                    "POSTGRESQL" => MotorBd.PostgreSql,
                    "SQLITE" => MotorBd.Sqlite,
                    _ => MotorBd.SqlServer
                };
            }
        }

        var simbolo = new Simbolo
        {
            Nombre = _nombreBd,
            NombreGenerado = _nombreBd,
            Categoria = CategoriaSimbolo.BaseDatos,
            Tipo = "base de datos",
            Ambito = "global",
            Linea = bd?.Linea ?? 1,
            Columna = bd?.Columna ?? 1
        };
        simbolo.Atributos.Add($"motor preferido {_motor}");
        Tabla.Global.Declarar("@bd", simbolo);
    }

    private List<InfoTabla> DeclararTablas(ProgramaNodo programa)
    {
        var lista = new List<InfoTabla>();
        foreach (var nodo in programa.Tablas)
        {
            var info = new InfoTabla { Nodo = nodo };
            lista.Add(info);
            ValidarNombre(nodo.Nombre, "la tabla", nodo.Linea, nodo.Columna);

            var simbolo = new Simbolo
            {
                Nombre = nodo.Nombre,
                NombreGenerado = nodo.Nombre,
                Categoria = CategoriaSimbolo.Tabla,
                Tipo = "tabla",
                Ambito = "global",
                Linea = nodo.Linea,
                Columna = nodo.Columna
            };
            simbolo.Atributos.Add($"{nodo.Columnas.Count} columnas");

            var previo = Tabla.Global.BuscarLocal(nodo.Nombre);
            if (!Tabla.Global.Declarar(nodo.Nombre, simbolo))
            {
                Error(CatalogoErrores.TablaDuplicada,
                    $"La tabla '{nodo.Nombre}' ya fue declarada en la línea {previo!.Linea}.", nodo.Linea, nodo.Columna,
                    "Cada tabla debe tener un nombre único (sin distinguir mayúsculas).");
                info.Descartada = true;
            }
        }

        return lista;
    }

    // ==================================================================
    // Pasada 2: columnas, tipos, restricciones y llave primaria
    // ==================================================================

    private void AnalizarColumnas(InfoTabla tabla)
    {
        var nodo = tabla.Nodo;
        tabla.Ambito = Tabla.AbrirAmbito($"Tabla {nodo.Nombre}");

        if (nodo.Columnas.Count == 0)
            Error(CatalogoErrores.TablaSinColumnas, $"La tabla '{nodo.Nombre}' no tiene columnas.", nodo.Linea, nodo.Columna);

        foreach (var columna in nodo.Columnas)
        {
            ValidarNombre(columna.Nombre, "la columna", columna.Linea, columna.Columna);
            var tipo = TiposDsl.Obtener(columna.Tipo.Nombre);

            var simbolo = new Simbolo
            {
                Nombre = columna.Nombre,
                NombreGenerado = columna.Tipo.Texto,
                Categoria = CategoriaSimbolo.Columna,
                Tipo = columna.Tipo.Texto,
                Ambito = tabla.Ambito.Nombre,
                Linea = columna.Linea,
                Columna = columna.Columna
            };
            foreach (var r in columna.Restricciones)
            {
                var descripcion = DescribirRestriccion(r);
                if (descripcion.Length > 0) simbolo.Atributos.Add(descripcion);
            }

            var info = new InfoColumna { Nodo = columna, Tipo = tipo, Simbolo = simbolo };
            var previo = tabla.Ambito.BuscarLocal(columna.Nombre);
            if (!tabla.Ambito.Declarar(columna.Nombre, simbolo))
            {
                Error(CatalogoErrores.ColumnaDuplicada,
                    $"La columna '{columna.Nombre}' está duplicada en la tabla '{nodo.Nombre}' (ya existe '{previo!.Nombre}' en la línea {previo.Linea}).",
                    columna.Linea, columna.Columna);
                continue;
            }

            tabla.Columnas.Add(info);

            if (tipo is null)
            {
                ReportarTipoDesconocido(columna);
                continue;
            }

            ResolverParametros(info);
            ValidarRestriccionesDeColumna(tabla, info);
        }

        DeterminarLlavePrimaria(tabla);
        ValidarUnicosDeTabla(tabla);

        var simboloTabla = Tabla.Global.BuscarLocal(nodo.Nombre)!;
        if (tabla.Pk.Count > 0) simboloTabla.Atributos.Add($"PK({string.Join(", ", tabla.Pk.Select(c => c.Nodo.Nombre))})");
    }

    private void ReportarTipoDesconocido(ColumnaNodo columna)
    {
        string sugerencia;
        var tablaComoTipo = Tabla.Global.BuscarLocal(columna.Tipo.Nombre);
        if (tablaComoTipo is { Categoria: CategoriaSimbolo.Tabla })
        {
            sugerencia = $"Para relacionar con '{tablaComoTipo.Nombre}' use: {columna.Nombre}Id: ENTERO FK({tablaComoTipo.Nombre})";
        }
        else
        {
            var t = TiposDsl.Sugerir(columna.Tipo.Nombre);
            sugerencia = t is null
                ? "Tipos válidos: ENTERO, ENTERO_LARGO, DECIMAL, REAL, TEXTO, TEXTO_LARGO, CARACTER, BOOLEANO, FECHA, FECHAHORA, UUID."
                : $"¿Quiso decir '{t}'?";
        }

        Error(CatalogoErrores.TipoNoReconocido,
            $"Tipo de dato '{columna.Tipo.Nombre}' no reconocido en la columna '{columna.Nombre}'.",
            columna.Tipo.Linea, columna.Tipo.Columna, sugerencia);
    }

    /// <summary>Valida los parámetros del tipo (n), (p, s) y aplica los valores por defecto.</summary>
    private void ResolverParametros(InfoColumna c)
    {
        var tipo = c.Tipo!;
        var nodo = c.Nodo.Tipo;
        var p = nodo.Parametros;

        switch (tipo.Parametros)
        {
            case ParametrosTipo.Ninguno:
                if (p.Count > 0)
                    Error(CatalogoErrores.ParametrosDeTipoInvalidos, $"El tipo {tipo.Dsl} no admite parámetros.", nodo.Linea, nodo.Columna,
                        $"Escriba solo {tipo.Dsl}.");
                break;

            case ParametrosTipo.Longitud:
                if (p.Count == 0)
                {
                    c.Longitud = tipo.Dsl == "TEXTO" ? TiposDsl.LongitudTextoPorDefecto : 1;
                    if (tipo.Dsl == "TEXTO")
                        Advertencia(CatalogoErrores.TextoSinLongitud,
                            $"La columna '{c.Nodo.Nombre}' es TEXTO sin longitud; se usará TEXTO({TiposDsl.LongitudTextoPorDefecto}).",
                            nodo.Linea, nodo.Columna, "Indique la longitud, por ejemplo TEXTO(100).");
                }
                else if (p.Count > 1 || !EsEntero(p[0]) || p[0] < 1 || p[0] > TiposDsl.LongitudTextoMaxima)
                {
                    Error(CatalogoErrores.ParametrosDeTipoInvalidos,
                        $"{nodo.Texto} no es válido: la longitud debe ser un entero entre 1 y {TiposDsl.LongitudTextoMaxima}.", nodo.Linea, nodo.Columna,
                        p.Count > 0 && p[0] > TiposDsl.LongitudTextoMaxima ? "Para textos más largos use TEXTO_LARGO." : null);
                }
                else c.Longitud = (int)p[0];
                break;

            case ParametrosTipo.PrecisionEscala:
                var precision = p.Count > 0 ? p[0] : TiposDsl.PrecisionPorDefecto;
                var escala = p.Count > 1 ? p[1] : (p.Count == 1 ? 0 : TiposDsl.EscalaPorDefecto);
                if (!EsEntero(precision) || !EsEntero(escala) || precision < 1 || precision > 38 || escala < 0 || escala > precision)
                    Error(CatalogoErrores.ParametrosDeTipoInvalidos,
                        $"{nodo.Texto} no es válido: la precisión debe estar entre 1 y 38 y la escala entre 0 y la precisión.", nodo.Linea, nodo.Columna,
                        "Ejemplo: DECIMAL(10, 2) admite 8 dígitos enteros y 2 decimales.");
                else
                {
                    c.Precision = (int)precision;
                    c.Escala = (int)escala;
                }
                break;
        }

        if (c.Longitud is not null || c.Precision is not null) c.Simbolo.Atributos.Insert(0, $"tipo {TipoTexto(c)}");
    }

    private void ValidarRestriccionesDeColumna(InfoTabla tabla, InfoColumna c)
    {
        var col = c.Nodo;
        var tipo = c.Tipo!;

        foreach (var grupo in col.Restricciones.GroupBy(r => r.Tipo).Where(g => g.Count() > 1))
        {
            var repetida = grupo.Skip(1).First();
            Error(CatalogoErrores.RestriccionDuplicada,
                $"La restricción {repetida.NombreDsl} está repetida en la columna '{col.Nombre}'.", repetida.Linea, repetida.Columna);
        }

        var nulo = col.Obtener(TipoRestriccion.Nulo);
        if (nulo is not null && col.Tiene(TipoRestriccion.NoNulo))
            Error(CatalogoErrores.RestriccionesContradictorias,
                $"La columna '{col.Nombre}' no puede ser NULO y NO_NULO a la vez.", nulo.Linea, nulo.Columna);
        if (nulo is not null && col.Tiene(TipoRestriccion.Pk))
            Error(CatalogoErrores.RestriccionesContradictorias,
                $"La columna '{col.Nombre}' es PK y no puede admitir NULO.", nulo.Linea, nulo.Columna);

        if (col.Tiene(TipoRestriccion.Pk) && (col.Tiene(TipoRestriccion.NoNulo) || col.Tiene(TipoRestriccion.Unico)))
            Advertencia(CatalogoErrores.RestriccionRedundante,
                $"NO_NULO y UNICO son implícitos en la llave primaria '{col.Nombre}'.", col.Linea, col.Columna);

        var clave = col.Obtener(TipoRestriccion.Unico) ?? col.Obtener(TipoRestriccion.Pk);
        if (clave is not null && tipo.Familia == FamiliaTipo.Texto && c.Longitud > LongitudMaximaClave)
            Error(CatalogoErrores.UnicoNoPermitido,
                $"La columna '{col.Nombre}' es {TipoTexto(c)} y tiene {clave.NombreDsl}: un texto indexado admite como máximo {LongitudMaximaClave} caracteres.",
                clave.Linea, clave.Columna, $"Use TEXTO({LongitudMaximaClave}) o menos (límite de índices de SQL Server y MySQL).");

        var unico = col.Obtener(TipoRestriccion.Unico);
        if (unico is not null && !tipo.AdmiteUnico)
            Error(CatalogoErrores.UnicoNoPermitido,
                $"UNICO no se permite en la columna '{col.Nombre}' de tipo {tipo.Dsl}.", unico.Linea, unico.Columna,
                tipo.Dsl == "TEXTO_LARGO" ? "Use TEXTO(n) con una longitud máxima para poder indexarla." : null);

        var auto = col.Obtener(TipoRestriccion.Autoincremento);
        if (auto is not null)
        {
            if (!tipo.EsEntero)
                Error(CatalogoErrores.AutoincrementoInvalido,
                    $"AUTOINCREMENTO solo se permite en ENTERO o ENTERO_LARGO; '{col.Nombre}' es {tipo.Dsl}.", auto.Linea, auto.Columna);
            if (col.Tiene(TipoRestriccion.Defecto))
                Error(CatalogoErrores.AutoincrementoInvalido,
                    $"La columna '{col.Nombre}' no puede tener AUTOINCREMENTO y DEFECTO a la vez.", auto.Linea, auto.Columna);
        }

        var defecto = col.Obtener(TipoRestriccion.Defecto);
        if (defecto?.Valor is { } valor)
        {
            var problema = valor.Tipo == TipoValor.Nulo
                ? (col.Tiene(TipoRestriccion.NoNulo) || col.Tiene(TipoRestriccion.Pk) ? "la columna no admite NULO" : null)
                : ProblemaDeValor(valor, c);
            if (problema is not null)
                Error(CatalogoErrores.DefectoIncompatible,
                    $"DEFECTO {valor.Texto} no es válido para la columna '{col.Nombre}' ({TipoTexto(c)}): {problema}.", valor.Linea, valor.Columna);
        }

        var verificar = col.Obtener(TipoRestriccion.Verificar);
        if (verificar?.Condicion is { } condicion) ValidarCondicion(c, condicion, verificar);

        foreach (var accion in col.Restricciones.Where(r => r.Tipo is TipoRestriccion.EnBorrar or TipoRestriccion.EnActualizar))
        {
            if (!col.Tiene(TipoRestriccion.Fk))
                Error(CatalogoErrores.AccionSinFk,
                    $"{accion.NombreDsl} solo tiene sentido en una llave foránea; '{col.Nombre}' no tiene FK.", accion.Linea, accion.Columna,
                    $"Agregue FK antes: {col.Nombre}: {col.Tipo.Texto} FK(Tabla) {accion.NombreDsl} ...");
            else if (accion.Accion == AccionReferencial.Nulo && (col.Tiene(TipoRestriccion.NoNulo) || col.Tiene(TipoRestriccion.Pk)))
                Error(CatalogoErrores.RestriccionesContradictorias,
                    $"{accion.NombreDsl} NULO no es posible: la columna '{col.Nombre}' no admite NULO.", accion.Linea, accion.Columna,
                    "Use CASCADA o RESTRINGIR, o quite NO_NULO.");
        }
    }

    private void ValidarCondicion(InfoColumna c, CondicionNodo condicion, RestriccionNodo nodo)
    {
        var tipo = c.Tipo!;
        void Fallo(string motivo) => Error(CatalogoErrores.VerificarIncompatible,
            $"VERIFICAR({condicion.Texto}) no es válido para la columna '{c.Nodo.Nombre}' ({TipoTexto(c)}): {motivo}.", nodo.Linea, nodo.Columna);

        if (tipo.Familia is FamiliaTipo.Booleano or FamiliaTipo.Uuid)
        {
            Fallo($"no se pueden verificar condiciones sobre {tipo.Dsl}");
            return;
        }

        foreach (var v in condicion.Valores)
        {
            if (v.Tipo == TipoValor.Nulo)
            {
                Fallo("NULO no se puede comparar; use NO_NULO");
                return;
            }

            if (v.Tipo == TipoValor.Ahora)
            {
                Fallo("AHORA no se permite en VERIFICAR porque MySQL y SQLite rechazan funciones no deterministas en CHECK");
                return;
            }

            var problema = ProblemaDeValor(v, c);
            if (problema is not null)
            {
                Fallo($"el valor {v.Texto} {problema}");
                return;
            }
        }

        if (condicion.Tipo == TipoCondicion.Entre && Comparar(condicion.Valores[0], condicion.Valores[1]) > 0)
            Fallo("el límite inferior es mayor que el superior");

        if (condicion.Tipo == TipoCondicion.En && condicion.Valores.Select(v => v.Texto).Distinct().Count() < condicion.Valores.Count)
            Fallo("la lista tiene valores repetidos");
    }

    /// <summary>Devuelve null si el valor es compatible con la columna, o el motivo si no lo es.</summary>
    private static string? ProblemaDeValor(ValorNodo valor, InfoColumna c)
    {
        var tipo = c.Tipo!;
        switch (valor.Tipo)
        {
            case TipoValor.Numero:
                if (!tipo.EsNumerico) return $"se esperaba un valor de tipo {tipo.Dsl}, no un número";
                if (tipo.EsEntero && !EsEntero(valor.Numero)) return "la columna es entera y el valor tiene decimales";
                if (tipo.Familia == FamiliaTipo.Decimal && c.Precision is int p && c.Escala is int s)
                {
                    var abs = Math.Abs(valor.Numero);
                    var enteros = abs < 1 ? 0 : decimal.Truncate(abs).ToString(CultureInfo.InvariantCulture).Length;
                    var decimales = BitConverter.GetBytes(decimal.GetBits(valor.Numero)[3])[2];
                    if (enteros > p - s || decimales > s) return $"no cabe en DECIMAL({p}, {s})";
                }
                return null;

            case TipoValor.Cadena:
                if (tipo.Familia == FamiliaTipo.Texto)
                    return c.Longitud is int n && valor.Cadena.Length > n ? $"tiene {valor.Cadena.Length} caracteres y la columna admite {n}" : null;
                if (tipo.Familia == FamiliaTipo.Fecha)
                    return DateTime.TryParseExact(valor.Cadena, new[] { "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss" },
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
                        ? null
                        : "no es una fecha válida (use \"AAAA-MM-DD\")";
                if (tipo.Familia == FamiliaTipo.Uuid)
                    return Guid.TryParse(valor.Cadena, out _) ? null : "no es un UUID válido";
                return $"se esperaba un valor de tipo {tipo.Dsl}, no una cadena";

            case TipoValor.Booleano:
                return tipo.Familia == FamiliaTipo.Booleano ? null : "VERDADERO/FALSO solo aplican a BOOLEANO";

            case TipoValor.Ahora:
                return tipo.Familia == FamiliaTipo.Fecha ? null : "AHORA solo aplica a FECHA y FECHAHORA";

            default:
                return null;
        }
    }

    private static int Comparar(ValorNodo a, ValorNodo b) =>
        a.Tipo == TipoValor.Numero && b.Tipo == TipoValor.Numero
            ? a.Numero.CompareTo(b.Numero)
            : string.CompareOrdinal(a.Cadena, b.Cadena);

    private void DeterminarLlavePrimaria(InfoTabla tabla)
    {
        var nodo = tabla.Nodo;
        var deColumna = tabla.Columnas.Where(c => c.Nodo.Tiene(TipoRestriccion.Pk)).ToList();
        var deTabla = nodo.Restricciones.Where(r => r.EsPk).ToList();

        if (deTabla.Count > 1)
            Error(CatalogoErrores.VariasLlavesPrimarias, $"La tabla '{nodo.Nombre}' declara PK(...) más de una vez.", deTabla[1].Linea, deTabla[1].Columna);
        if (deColumna.Count > 1)
            Error(CatalogoErrores.VariasLlavesPrimarias,
                $"La tabla '{nodo.Nombre}' marca PK en varias columnas ('{deColumna[0].Nodo.Nombre}' y '{deColumna[1].Nodo.Nombre}').",
                deColumna[1].Nodo.Linea, deColumna[1].Nodo.Columna,
                $"Para una llave compuesta escriba: PK({string.Join(", ", deColumna.Select(c => c.Nodo.Nombre))})");
        if (deColumna.Count > 0 && deTabla.Count > 0)
            Error(CatalogoErrores.VariasLlavesPrimarias,
                $"La tabla '{nodo.Nombre}' tiene PK en la columna '{deColumna[0].Nodo.Nombre}' y además PK(...).", deTabla[0].Linea, deTabla[0].Columna);

        if (deTabla.Count > 0)
        {
            foreach (var (nombre, linea, columna) in deTabla[0].Columnas)
            {
                var c = tabla.Buscar(nombre);
                if (c is null) ColumnaInexistente(tabla, nombre, linea, columna, "PK(...)");
                else if (tabla.Pk.Contains(c))
                    Error(CatalogoErrores.ColumnaInexistenteEnRestriccion, $"La columna '{nombre}' está repetida en PK(...).", linea, columna);
                else tabla.Pk.Add(c);
            }
        }
        else if (deColumna.Count > 0)
        {
            tabla.Pk.Add(deColumna[0]);
        }
        else
        {
            Error(CatalogoErrores.SinLlavePrimaria, $"La tabla '{nodo.Nombre}' no tiene llave primaria.", nodo.Linea, nodo.Columna,
                "Agregue, por ejemplo: Id: ENTERO PK AUTOINCREMENTO");
            return;
        }

        foreach (var c in tabla.Pk)
        {
            if (c.Tipo is not null && !c.Tipo.AdmiteLlavePrimaria)
                Error(CatalogoErrores.TipoNoAdmiteLlavePrimaria,
                    $"La columna '{c.Nodo.Nombre}' es {c.Tipo.Dsl} y no puede formar parte de la llave primaria.",
                    c.Nodo.Tipo.Linea, c.Nodo.Tipo.Columna, "Use ENTERO, ENTERO_LARGO, TEXTO(n), CARACTER(n), FECHA o UUID.");
            if (deTabla.Count > 0 && c.Nodo.Obtener(TipoRestriccion.Nulo) is { } nulo)
                Error(CatalogoErrores.RestriccionesContradictorias,
                    $"La columna '{c.Nodo.Nombre}' forma parte de la PK y no puede admitir NULO.", nulo.Linea, nulo.Columna);
            c.Simbolo.Atributos.Insert(0, tabla.Pk.Count > 1 ? "PK (compuesta)" : "PK");
        }

        foreach (var c in tabla.Columnas.Where(c => c.Nodo.Tiene(TipoRestriccion.Autoincremento)))
        {
            if (tabla.Pk.Count != 1 || tabla.Pk[0] != c)
            {
                var auto = c.Nodo.Obtener(TipoRestriccion.Autoincremento)!;
                Error(CatalogoErrores.AutoincrementoInvalido,
                    $"AUTOINCREMENTO en '{c.Nodo.Nombre}' requiere que esa columna sea la única llave primaria de '{nodo.Nombre}'.",
                    auto.Linea, auto.Columna, "MySQL y SQLite solo permiten autoincremento en la llave primaria simple.");
            }
        }
    }

    private void ValidarUnicosDeTabla(InfoTabla tabla)
    {
        foreach (var c in tabla.Columnas.Where(c => c.Nodo.Tiene(TipoRestriccion.Unico) && !c.Nodo.Tiene(TipoRestriccion.Pk)))
            tabla.Unicos.Add(new List<InfoColumna> { c });

        foreach (var restriccion in tabla.Nodo.Restricciones.Where(r => !r.EsPk))
        {
            var columnas = new List<InfoColumna>();
            foreach (var (nombre, linea, columna) in restriccion.Columnas)
            {
                var c = tabla.Buscar(nombre);
                if (c is null) ColumnaInexistente(tabla, nombre, linea, columna, "UNICO(...)");
                else if (c.Tipo is { AdmiteUnico: false })
                    Error(CatalogoErrores.UnicoNoPermitido, $"UNICO no se permite sobre '{nombre}' de tipo {c.Tipo.Dsl}.", linea, columna);
                else if (!columnas.Contains(c)) columnas.Add(c);
            }

            if (columnas.Count > 0) tabla.Unicos.Add(columnas);
        }
    }

    // ==================================================================
    // Pasada 3: llaves foráneas e índices
    // ==================================================================

    private void ResolverLlavesForaneas(InfoTabla tabla, IReadOnlyDictionary<string, InfoTabla> mapa)
    {
        foreach (var c in tabla.Columnas)
        {
            var fk = c.Nodo.Obtener(TipoRestriccion.Fk);
            if (fk is null || c.Tipo is null) continue;

            var nombreDestino = fk.TablaReferenciada;
            var inferida = false;
            if (nombreDestino is null)
            {
                var nombre = c.Nodo.Nombre;
                if (nombre.Length > 2 && nombre.EndsWith("Id", StringComparison.OrdinalIgnoreCase) && mapa.ContainsKey(nombre[..^2]))
                {
                    nombreDestino = mapa[nombre[..^2]].Nodo.Nombre;
                    inferida = true;
                }
                else
                {
                    Error(CatalogoErrores.FkNoInferible,
                        $"No se puede deducir a qué tabla apunta la FK de la columna '{nombre}'.", fk.Linea, fk.Columna,
                        "Indique la tabla: FK(Tabla) o FK(Tabla.Columna). Solo se deduce si la columna se llama <Tabla>Id.");
                    continue;
                }
            }

            if (!mapa.TryGetValue(nombreDestino, out var destino))
            {
                var parecida = Sugerencias.MasParecida(nombreDestino, mapa.Keys);
                Error(CatalogoErrores.TablaReferenciadaInexistente,
                    $"La tabla '{nombreDestino}' referenciada por la columna '{c.Nodo.Nombre}' no existe.", fk.Linea, fk.Columna,
                    parecida is not null ? $"¿Quiso decir '{parecida}'?" : "Declare la tabla con TABLA; el orden de declaración no importa.");
                continue;
            }

            InfoColumna? columnaDestino;
            if (fk.ColumnaReferenciada is null)
            {
                if (destino.Pk.Count != 1)
                {
                    if (destino.Pk.Count > 1)
                        Error(CatalogoErrores.ColumnaReferenciadaInvalida,
                            $"La llave primaria de '{destino.Nodo.Nombre}' es compuesta; indique la columna: FK({destino.Nodo.Nombre}.Columna).",
                            fk.Linea, fk.Columna);
                    continue;
                }
                columnaDestino = destino.Pk[0];
            }
            else
            {
                columnaDestino = destino.Buscar(fk.ColumnaReferenciada);
                if (columnaDestino is null)
                {
                    var parecida = Sugerencias.MasParecida(fk.ColumnaReferenciada, destino.Columnas.Select(x => x.Nodo.Nombre));
                    Error(CatalogoErrores.ColumnaReferenciadaInvalida,
                        $"La columna '{fk.ColumnaReferenciada}' no existe en la tabla '{destino.Nodo.Nombre}'.", fk.Linea, fk.Columna,
                        parecida is not null ? $"¿Quiso decir '{parecida}'?" : null);
                    continue;
                }

                if (!destino.EsClaveCandidata(columnaDestino))
                {
                    Error(CatalogoErrores.ColumnaReferenciadaInvalida,
                        $"La columna '{destino.Nodo.Nombre}.{columnaDestino.Nodo.Nombre}' no es PK ni UNICO; una FK solo puede referenciar una clave.",
                        fk.Linea, fk.Columna, $"Marque '{columnaDestino.Nodo.Nombre}' como UNICO o referencie la PK.");
                    continue;
                }
            }

            if (columnaDestino.Tipo is null) continue;

            if (c.Tipo.Dsl != columnaDestino.Tipo.Dsl)
            {
                Error(CatalogoErrores.TiposIncompatiblesFk,
                    $"La llave foránea '{c.Nodo.Nombre}' es {TipoTexto(c)} pero '{destino.Nodo.Nombre}.{columnaDestino.Nodo.Nombre}' es {TipoTexto(columnaDestino)}.",
                    c.Nodo.Tipo.Linea, c.Nodo.Tipo.Columna,
                    $"Declárela como {c.Nodo.Nombre}: {TipoTexto(columnaDestino)} FK({destino.Nodo.Nombre})");
                continue;
            }

            if (c.Longitud != columnaDestino.Longitud || c.Precision != columnaDestino.Precision || c.Escala != columnaDestino.Escala)
                Advertencia(CatalogoErrores.LongitudFkDistinta,
                    $"La FK '{c.Nodo.Nombre}' es {TipoTexto(c)} y la columna referenciada es {TipoTexto(columnaDestino)}.",
                    c.Nodo.Tipo.Linea, c.Nodo.Tipo.Columna, $"Use {TipoTexto(columnaDestino)} en ambas columnas.");

            if (inferida)
                Advertencia(CatalogoErrores.FkInferida,
                    $"La FK de '{c.Nodo.Nombre}' se dedujo por su nombre: referencia a {destino.Nodo.Nombre}.{columnaDestino.Nodo.Nombre}.",
                    fk.Linea, fk.Columna, $"Escriba FK({destino.Nodo.Nombre}.{columnaDestino.Nodo.Nombre}) para hacerlo explícito.");

            var indice = c.Simbolo.Atributos.FindIndex(a => a.StartsWith("FK"));
            var textoFk = $"FK → {destino.Nodo.Nombre}.{columnaDestino.Nodo.Nombre}";
            if (indice >= 0) c.Simbolo.Atributos[indice] = textoFk; else c.Simbolo.Atributos.Add(textoFk);
            tabla.Fks.Add(new FkResuelta(c, destino, columnaDestino, inferida));
        }

        var simboloTabla = Tabla.Global.BuscarLocal(tabla.Nodo.Nombre)!;
        foreach (var destino in tabla.Fks.Select(f => f.Destino.Nodo.Nombre).Distinct())
            simboloTabla.Atributos.Add($"→ {destino}");
    }

    private List<(IndiceNodo Nodo, InfoTabla Tabla, List<InfoColumna> Columnas)> AnalizarIndices(
        ProgramaNodo programa, IReadOnlyDictionary<string, InfoTabla> mapa)
    {
        var resultado = new List<(IndiceNodo, InfoTabla, List<InfoColumna>)>();
        foreach (var indice in programa.Indices)
        {
            ValidarNombre(indice.Nombre, "el índice", indice.Linea, indice.Columna);

            if (!mapa.TryGetValue(indice.Tabla, out var tabla))
            {
                var parecida = Sugerencias.MasParecida(indice.Tabla, mapa.Keys);
                Error(CatalogoErrores.IndiceInvalido, $"El índice '{indice.Nombre}' se declara sobre la tabla '{indice.Tabla}', que no existe.",
                    indice.Linea, indice.Columna, parecida is not null ? $"¿Quiso decir '{parecida}'?" : null);
                continue;
            }

            var simbolo = new Simbolo
            {
                Nombre = indice.Nombre,
                NombreGenerado = indice.Nombre,
                Categoria = CategoriaSimbolo.Indice,
                Tipo = indice.Unico ? "índice único" : "índice",
                Ambito = "global",
                Linea = indice.Linea,
                Columna = indice.Columna
            };
            simbolo.Atributos.Add($"{tabla.Nodo.Nombre}({string.Join(", ", indice.Columnas.Select(c => c.Nombre))})");

            var previo = Tabla.Global.BuscarLocal("idx:" + indice.Nombre);
            if (!Tabla.Global.Declarar("idx:" + indice.Nombre, simbolo))
            {
                Error(CatalogoErrores.IndiceInvalido, $"Ya existe un índice llamado '{indice.Nombre}' (línea {previo!.Linea}).", indice.Linea, indice.Columna);
                continue;
            }

            var columnas = new List<InfoColumna>();
            foreach (var (nombre, linea, columna) in indice.Columnas)
            {
                var c = tabla.Buscar(nombre);
                if (c is null) ColumnaInexistente(tabla, nombre, linea, columna, $"INDICE {indice.Nombre}");
                else if (indice.Unico && c.Tipo is { AdmiteUnico: false })
                    Error(CatalogoErrores.UnicoNoPermitido, $"Un índice único no puede incluir '{nombre}' de tipo {c.Tipo.Dsl}.", linea, columna);
                else if (!columnas.Contains(c)) columnas.Add(c);
            }

            if (columnas.Count == 0) continue;

            if (columnas.SequenceEqual(tabla.Pk) || tabla.Unicos.Any(u => u.SequenceEqual(columnas)))
                Advertencia(CatalogoErrores.IndiceRedundante,
                    $"El índice '{indice.Nombre}' repite las columnas de la PK o de un UNICO, que ya están indexadas.", indice.Linea, indice.Columna);

            resultado.Add((indice, tabla, columnas));
        }

        return resultado;
    }

    // ==================================================================
    // Representación intermedia y orden de creación
    // ==================================================================

    private ModeloEsquema ConstruirModelo(List<InfoTabla> tablas, List<(IndiceNodo Nodo, InfoTabla Tabla, List<InfoColumna> Columnas)> indices)
    {
        var modelo = new ModeloEsquema { Nombre = _nombreBd, Descripcion = _descripcion, MotorPreferido = _motor };
        var tablasModelo = new Dictionary<InfoTabla, TablaModelo>();
        var columnasModelo = new Dictionary<InfoColumna, ColumnaModelo>();

        foreach (var t in tablas)
        {
            var tm = new TablaModelo { Nombre = t.Nodo.Nombre, Linea = t.Nodo.Linea };
            foreach (var c in t.Columnas)
            {
                var esPk = t.Pk.Contains(c);
                var cm = new ColumnaModelo
                {
                    Nombre = c.Nodo.Nombre,
                    Tipo = c.Tipo!,
                    Linea = c.Nodo.Linea,
                    Longitud = c.Longitud,
                    Precision = c.Precision,
                    Escala = c.Escala,
                    EsPk = esPk,
                    NoNulo = esPk || c.Nodo.Tiene(TipoRestriccion.NoNulo),
                    Unico = !esPk && c.Nodo.Tiene(TipoRestriccion.Unico),
                    Autoincremento = c.Nodo.Tiene(TipoRestriccion.Autoincremento),
                    Defecto = c.Nodo.Obtener(TipoRestriccion.Defecto)?.Valor,
                    Verificar = c.Nodo.Obtener(TipoRestriccion.Verificar)?.Condicion
                };
                tm.Columnas.Add(cm);
                columnasModelo[c] = cm;
            }

            tm.LlavePrimaria.AddRange(t.Pk.Select(c => columnasModelo[c]));
            tm.Unicos.AddRange(t.Unicos.Select(u => u.Select(c => columnasModelo[c]).ToList()));
            modelo.Tablas.Add(tm);
            tablasModelo[t] = tm;
        }

        foreach (var t in tablas)
        foreach (var fk in t.Fks)
        {
            var tm = tablasModelo[t];
            var destino = tablasModelo[fk.Destino];
            tm.LlavesForaneas.Add(new LlaveForaneaModelo
            {
                Nombre = Nombres.Restriccion("FK", tm.Nombre, destino.Nombre, fk.Columna.Nodo.Nombre),
                Tabla = tm,
                Columna = columnasModelo[fk.Columna],
                TablaDestino = destino,
                ColumnaDestino = columnasModelo[fk.ColumnaDestino],
                EnBorrar = fk.Columna.Nodo.Obtener(TipoRestriccion.EnBorrar)?.Accion,
                EnActualizar = fk.Columna.Nodo.Obtener(TipoRestriccion.EnActualizar)?.Accion,
                Inferida = fk.Inferida
            });
        }

        foreach (var (nodo, tabla, columnas) in indices)
        {
            var im = new IndiceModelo { Nombre = nodo.Nombre, Tabla = tablasModelo[tabla], Unico = nodo.Unico };
            im.Columnas.AddRange(columnas.Select(c => columnasModelo[c]));
            modelo.Indices.Add(im);
        }

        OrdenarTablas(modelo);
        return modelo;
    }

    /// <summary>
    /// Ordenamiento topológico (algoritmo de Kahn): una tabla se crea después de
    /// las tablas que referencia. Si hay un ciclo, se rompe tomando la tabla con
    /// menos dependencias pendientes y se informa con ADV006 qué tablas lo forman.
    /// </summary>
    private void OrdenarTablas(ModeloEsquema modelo)
    {
        IEnumerable<TablaModelo> Dependencias(TablaModelo t) =>
            t.LlavesForaneas.Select(f => f.TablaDestino).Where(d => d != t).Distinct();

        var restantes = new List<TablaModelo>(modelo.Tablas);
        while (restantes.Count > 0)
        {
            var listas = restantes.Where(t => Dependencias(t).All(modelo.OrdenCreacion.Contains)).ToList();
            if (listas.Count == 0)
            {
                // Ciclo: se toma la tabla con menos dependencias sin crear (sus FK se agregan después).
                listas.Add(restantes.OrderBy(t => Dependencias(t).Count(d => !modelo.OrdenCreacion.Contains(d))).First());
                modelo.TieneCiclos = true;
            }

            foreach (var t in listas)
            {
                modelo.OrdenCreacion.Add(t);
                restantes.Remove(t);
            }
        }

        if (!modelo.TieneCiclos) return;

        // Una tabla está en un ciclo si, siguiendo sus FK, puede volver a sí misma.
        bool LlegaA(TablaModelo desde, TablaModelo objetivo)
        {
            var visitadas = new HashSet<TablaModelo>();
            var pila = new Stack<TablaModelo>(Dependencias(desde));
            while (pila.Count > 0)
            {
                var actual = pila.Pop();
                if (actual == objetivo) return true;
                if (!visitadas.Add(actual)) continue;
                foreach (var d in Dependencias(actual)) pila.Push(d);
            }
            return false;
        }

        var enCiclo = modelo.Tablas.Where(t => LlegaA(t, t)).ToList();
        Advertencia(CatalogoErrores.DependenciaCircular,
            $"Las tablas {string.Join(" y ", enCiclo.Select(t => t.Nombre))} se referencian en ciclo; las llaves foráneas se crean al final con ALTER TABLE.",
            enCiclo[0].Linea, 1, "Verifique que al menos una de esas FK admita NULO para poder insertar datos.");
    }

    // ==================================================================
    // Utilidades
    // ==================================================================

    private void ValidarNombre(string nombre, string que, int linea, int columna)
    {
        if (nombre.Length > Nombres.LongitudMaxima)
            Error(CatalogoErrores.NombreDemasiadoLargo,
                $"El nombre de {que} '{nombre[..20]}...' tiene {nombre.Length} caracteres; el máximo es {Nombres.LongitudMaxima}.", linea, columna);
        else if (Nombres.ReservadasSql.Contains(nombre))
            Advertencia(CatalogoErrores.PalabraReservadaSql,
                $"'{nombre}' es palabra reservada en SQL; se generará delimitado ([{nombre}], `{nombre}`, \"{nombre}\").", linea, columna,
                $"Considere un nombre más específico, por ejemplo '{nombre}Sistema'.");
    }

    private void ColumnaInexistente(InfoTabla tabla, string nombre, int linea, int columna, string donde)
    {
        var parecida = Sugerencias.MasParecida(nombre, tabla.Columnas.Select(c => c.Nodo.Nombre));
        Error(CatalogoErrores.ColumnaInexistenteEnRestriccion,
            $"{donde} usa la columna '{nombre}', que no existe en la tabla '{tabla.Nodo.Nombre}'.", linea, columna,
            parecida is not null ? $"¿Quiso decir '{parecida}'?" : $"Columnas disponibles: {string.Join(", ", tabla.Columnas.Select(c => c.Nodo.Nombre))}.");
    }

    private static string TipoTexto(InfoColumna c) => c.Tipo?.Parametros switch
    {
        ParametrosTipo.Longitud when c.Longitud is not null => $"{c.Tipo.Dsl}({c.Longitud})",
        ParametrosTipo.PrecisionEscala when c.Precision is not null => $"{c.Tipo.Dsl}({c.Precision}, {c.Escala})",
        _ => c.Tipo?.Dsl ?? c.Nodo.Tipo.Nombre
    };

    private static bool EsEntero(decimal valor) => valor == decimal.Truncate(valor);

    private static string DescribirRestriccion(RestriccionNodo r) => r.Tipo switch
    {
        TipoRestriccion.Fk => r.TablaReferenciada is null ? "FK" : $"FK → {r.TablaReferenciada}{(r.ColumnaReferenciada is null ? "" : "." + r.ColumnaReferenciada)}",
        TipoRestriccion.Defecto => $"DEFECTO {r.Valor?.Texto}",
        TipoRestriccion.Verificar => $"VERIFICAR({r.Condicion?.Texto})",
        TipoRestriccion.EnBorrar or TipoRestriccion.EnActualizar => $"{r.NombreDsl} {r.Accion.ToString()!.ToUpperInvariant()}",
        TipoRestriccion.Pk => "",
        _ => r.NombreDsl
    };

    private void Error(string codigo, string mensaje, int linea, int columna, string? sugerencia = null) =>
        _diagnosticos.Error(codigo, FaseCompilacion.Semantico, mensaje, linea, columna, sugerencia);

    private void Advertencia(string codigo, string mensaje, int linea, int columna, string? sugerencia = null) =>
        _diagnosticos.Advertencia(codigo, FaseCompilacion.Semantico, mensaje, linea, columna, sugerencia);
}

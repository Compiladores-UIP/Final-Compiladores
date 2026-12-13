using CompiladorEsquemasBD.Core.AST;
using CompiladorEsquemasBD.Core.Errores;
using CompiladorEsquemasBD.Core.Lexico;
using CompiladorEsquemasBD.Core.Semantico;

namespace CompiladorEsquemasBD.Core.Sintactico;

/// <summary>
/// FASE 2 — Análisis sintáctico (parser).
/// Analizador descendente recursivo LL(1): cada regla de la gramática EBNF
/// es un método. Construye el AST y, ante un error, aplica recuperación en
/// modo pánico (sincroniza en la siguiente columna, tabla o índice) para
/// seguir reportando errores en la misma compilación.
///
/// Gramática (resumen; ver docs/Gramatica_EBNF.md):
///   programa         = [ basedatos ] { tabla | indice } EOF
///   basedatos        = "BASEDATOS" IDENT [ "{" { opcionBd } "}" ]
///   opcionBd         = "DESCRIPCION" CADENA | "MOTOR" motor
///   tabla            = "TABLA" IDENT "{" { columna | restriccionTabla } "}"
///   columna          = IDENT ":" tipo { restriccion }
///   tipo             = ( TIPO_DATO | IDENT ) [ "(" NUMERO [ "," NUMERO ] ")" ]
///   restriccion      = "PK" | "UNICO" | "NO_NULO" | "NULO" | "AUTOINCREMENTO"
///                    | "FK" [ "(" IDENT [ "." IDENT ] ")" ]
///                    | ( "EN_BORRAR" | "EN_ACTUALIZAR" ) ( "CASCADA" | "RESTRINGIR" | "NULO" )
///                    | "DEFECTO" valor | "VERIFICAR" "(" condicion ")"
///   condicion        = operador valor | "ENTRE" valor "Y" valor | "EN" "(" valor { "," valor } ")"
///   restriccionTabla = ( "PK" | "UNICO" ) "(" IDENT { "," IDENT } ")"
///   indice           = "INDICE" IDENT "EN" IDENT "(" IDENT { "," IDENT } ")" [ "UNICO" ]
/// </summary>
public sealed class AnalizadorSintactico
{
    /// <summary>Excepción interna usada para desenrollar la pila hasta un punto de sincronización.</summary>
    private sealed class ErrorSintactico : Exception
    {
    }

    private static readonly string[] NombresRestricciones =
        { "PK", "FK", "UNICO", "NO_NULO", "NULO", "AUTOINCREMENTO", "DEFECTO", "VERIFICAR", "EN_BORRAR", "EN_ACTUALIZAR" };

    /// <summary>Equivalencias en SQL/inglés para sugerir la palabra correcta del lenguaje.</summary>
    private static readonly IReadOnlyDictionary<string, string> EquivalenciasSql = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["UNIQUE"] = "UNICO", ["PRIMARY"] = "PK", ["KEY"] = "PK", ["FOREIGN"] = "FK", ["REFERENCES"] = "FK",
        ["NOT_NULL"] = "NO_NULO", ["NOTNULL"] = "NO_NULO", ["NOT"] = "NO_NULO", ["NULL"] = "NULO",
        ["DEFAULT"] = "DEFECTO", ["CHECK"] = "VERIFICAR", ["AUTO_INCREMENT"] = "AUTOINCREMENTO", ["IDENTITY"] = "AUTOINCREMENTO",
        ["ON_DELETE"] = "EN_BORRAR", ["ON_UPDATE"] = "EN_ACTUALIZAR", ["CASCADE"] = "CASCADA", ["RESTRICT"] = "RESTRINGIR",
        ["TABLE"] = "TABLA", ["DATABASE"] = "BASEDATOS", ["INDEX"] = "INDICE", ["TRUE"] = "VERDADERO", ["FALSE"] = "FALSO",
        ["BETWEEN"] = "ENTRE", ["IN"] = "EN", ["AND"] = "Y", ["NOW"] = "AHORA",
    };

    private readonly IReadOnlyList<Token> _tokens;
    private readonly ListaDiagnosticos _diagnosticos;
    private int _posicion;

    public AnalizadorSintactico(IReadOnlyList<Token> tokens, ListaDiagnosticos diagnosticos)
    {
        if (tokens.Count == 0 || tokens[^1].Tipo != TokenTipo.FinArchivo)
        {
            var ultimo = tokens.Count > 0 ? tokens[^1] : null;
            tokens = tokens.Append(new Token(TokenTipo.FinArchivo, "<EOF>", null, ultimo?.Linea ?? 1, ultimo?.Columna ?? 1)).ToList();
        }

        _tokens = tokens;
        _diagnosticos = diagnosticos;
    }

    // ==================================================================
    // programa = [ basedatos ] { tabla | indice } EOF
    // ==================================================================

    public ProgramaNodo Analizar()
    {
        var programa = new ProgramaNodo();

        while (!Es(TokenTipo.FinArchivo) && !_diagnosticos.LimiteAlcanzado)
        {
            var inicio = _posicion;
            try
            {
                switch (Actual.Tipo)
                {
                    case TokenTipo.BaseDatos:
                        var bd = ParsearBaseDatos();
                        if (programa.BaseDatos is not null)
                            ErrorSinLanzar(CatalogoErrores.BaseDatosDuplicadaOFueraDeLugar, "Solo se permite un bloque BASEDATOS por programa.", bd.Linea, bd.Columna);
                        else if (programa.Tablas.Count > 0 || programa.Indices.Count > 0)
                            ErrorSinLanzar(CatalogoErrores.BaseDatosDuplicadaOFueraDeLugar, "BASEDATOS debe declararse antes de las tablas.", bd.Linea, bd.Columna,
                                "Mueva el bloque BASEDATOS al inicio del archivo.");
                        else
                            programa.BaseDatos = bd;
                        break;

                    case TokenTipo.Tabla:
                        programa.Tablas.Add(ParsearTabla());
                        break;

                    case TokenTipo.Indice:
                        programa.Indices.Add(ParsearIndice());
                        break;

                    default:
                        throw Error(CatalogoErrores.InstruccionNoValida,
                            $"Se esperaba BASEDATOS, TABLA o INDICE pero se encontró {Describir(Actual)}.", Actual,
                            SugerirMayusculas(Actual) ?? "Cada definición empieza con BASEDATOS, TABLA o INDICE.");
                }
            }
            catch (ErrorSintactico)
            {
                SincronizarNivelSuperior();
            }

            if (_posicion == inicio && !Es(TokenTipo.FinArchivo)) Avanzar(); // garantiza progreso
        }

        return programa;
    }

    // ==================================================================
    // basedatos = "BASEDATOS" IDENT [ "{" { opcionBd } "}" ]
    // ==================================================================

    private BaseDatosNodo ParsearBaseDatos()
    {
        var palabra = Consumir(TokenTipo.BaseDatos, "BASEDATOS");
        var nombre = ConsumirNombre("el nombre de la base de datos", "Ejemplo: BASEDATOS Biblioteca");
        var bd = new BaseDatosNodo(nombre.Lexema, palabra.Linea, palabra.Columna);
        if (!Es(TokenTipo.LlaveAbre)) return bd;

        var abre = Avanzar();
        while (!Es(TokenTipo.LlaveCierra) && !Es(TokenTipo.FinArchivo) && !EsInicioDeBloque())
        {
            var inicio = _posicion;
            try
            {
                bd.Opciones.Add(ParsearOpcionBd());
            }
            catch (ErrorSintactico)
            {
                while (!Es(TokenTipo.FinArchivo) && !Es(TokenTipo.LlaveCierra) && !EsInicioDeBloque()
                       && !Es(TokenTipo.Descripcion) && !Es(TokenTipo.Motor))
                    Avanzar();
            }

            if (_posicion == inicio) Avanzar();
        }

        CerrarBloque(abre, $"el bloque BASEDATOS '{bd.Nombre}'");
        return bd;
    }

    private OpcionBdNodo ParsearOpcionBd()
    {
        var t = Actual;
        switch (t.Tipo)
        {
            case TokenTipo.Descripcion:
                Avanzar();
                var texto = (string)Consumir(TokenTipo.Cadena, "la descripción entre comillas", "Ejemplo: DESCRIPCION \"Sistema de ventas\"").Valor!;
                return new OpcionBdNodo(TipoOpcionBd.Descripcion, texto, t.Linea, t.Columna);

            case TokenTipo.Motor:
                Avanzar();
                if (!PalabrasReservadas.EsMotor(Actual.Tipo))
                    throw Error(CatalogoErrores.TokenInesperado, $"Se esperaba un motor de base de datos pero se encontró {Describir(Actual)}.", Actual,
                        "Motores: SQLSERVER, MYSQL, POSTGRESQL, SQLITE.");
                return new OpcionBdNodo(TipoOpcionBd.Motor, Avanzar().Lexema, t.Linea, t.Columna);

            default:
                throw Error(CatalogoErrores.OpcionBdDesconocida, $"Opción de BASEDATOS desconocida '{t.Lexema}'.", t,
                    SugerirMayusculas(t) ?? "Opciones válidas: DESCRIPCION, MOTOR.");
        }
    }

    // ==================================================================
    // tabla = "TABLA" IDENT "{" { columna | restriccionTabla } "}"
    // ==================================================================

    private TablaNodo ParsearTabla()
    {
        Consumir(TokenTipo.Tabla, "TABLA");
        var nombre = ConsumirNombre("el nombre de la tabla", "Ejemplo: TABLA Usuario { ... }");
        var abre = Consumir(TokenTipo.LlaveAbre, $"'{{' después de TABLA {nombre.Lexema}");
        var tabla = new TablaNodo(nombre.Lexema, nombre.Linea, nombre.Columna);

        while (!Es(TokenTipo.LlaveCierra) && !Es(TokenTipo.FinArchivo) && !EsInicioDeBloque())
        {
            var inicio = _posicion;
            try
            {
                if (EsRestriccionDeTabla())
                    tabla.Restricciones.Add(ParsearRestriccionTabla());
                else
                    tabla.Columnas.Add(ParsearColumna());
            }
            catch (ErrorSintactico)
            {
                SincronizarColumna();
            }

            if (_posicion == inicio) Avanzar();
        }

        CerrarBloque(abre, $"la tabla '{tabla.Nombre}'");
        return tabla;
    }

    // restriccionTabla = ( "PK" | "UNICO" ) "(" IDENT { "," IDENT } ")"
    private RestriccionTablaNodo ParsearRestriccionTabla()
    {
        var palabra = Avanzar();
        var nodo = new RestriccionTablaNodo(palabra.Tipo == TokenTipo.Pk, palabra.Linea, palabra.Columna);
        Consumir(TokenTipo.ParenAbre, $"'(' después de {palabra.Lexema}");
        ListaDeNombres(nodo.Columnas, "el nombre de una columna");
        Consumir(TokenTipo.ParenCierra, $"')' para cerrar {palabra.Lexema}(...)");
        return nodo;
    }

    // ==================================================================
    // columna = IDENT ":" tipo { restriccion }
    // ==================================================================

    private ColumnaNodo ParsearColumna()
    {
        var nombre = ConsumirNombre("el nombre de una columna", "Formato: Nombre: TIPO [restricciones]");
        var dosPuntos = Consumir(TokenTipo.DosPuntos, $"':' después de la columna '{nombre.Lexema}'", $"Ejemplo: {nombre.Lexema}: TEXTO(100)");
        var tipo = ParsearTipo(dosPuntos);
        var columna = new ColumnaNodo(nombre.Lexema, tipo, nombre.Linea, nombre.Columna);

        while (true)
        {
            if (PalabrasReservadas.EsRestriccion(Actual.Tipo) && Siguiente.Tipo != TokenTipo.DosPuntos && !EsRestriccionDeTabla())
            {
                columna.Restricciones.Add(ParsearRestriccion());
                continue;
            }

            // Palabra suelta en la misma línea que no inicia otra columna: restricción mal escrita.
            if (Es(TokenTipo.Identificador) && Actual.Linea == Anterior.Linea && Siguiente.Tipo != TokenTipo.DosPuntos)
            {
                var desconocido = Avanzar();
                var sugerencia = PalabrasReservadas.BuscarSinDistinguirMayusculas(desconocido.Lexema)
                                 ?? EquivalenciasSql.GetValueOrDefault(desconocido.Lexema)
                                 ?? Sugerencias.MasParecida(desconocido.Lexema.ToUpperInvariant(), NombresRestricciones);
                _diagnosticos.Error(CatalogoErrores.RestriccionDesconocida, FaseCompilacion.Sintactico,
                    $"Restricción desconocida '{desconocido.Lexema}' en la columna '{columna.Nombre}'.",
                    desconocido.Linea, desconocido.Columna,
                    sugerencia is not null
                        ? $"¿Quiso decir '{sugerencia}'?"
                        : "Restricciones válidas: PK, FK, UNICO, NO_NULO, NULO, AUTOINCREMENTO, DEFECTO, VERIFICAR, EN_BORRAR, EN_ACTUALIZAR.");

                if (Es(TokenTipo.ParenAbre))
                {
                    while (!Es(TokenTipo.ParenCierra) && !Es(TokenTipo.FinArchivo) && Actual.Linea == desconocido.Linea) Avanzar();
                    if (Es(TokenTipo.ParenCierra)) Avanzar();
                }
                continue;
            }

            break;
        }

        return columna;
    }

    // tipo = ( TIPO_DATO | IDENT ) [ "(" NUMERO [ "," NUMERO ] ")" ]
    private TipoNodo ParsearTipo(Token dosPuntos)
    {
        var t = Actual;
        var enMismaLinea = t.Linea == dosPuntos.Linea;

        if (!enMismaLinea || (t.Tipo != TokenTipo.TipoDato && t.Tipo != TokenTipo.Identificador))
            throw Error(CatalogoErrores.SeEsperabaTipo,
                $"Se esperaba un tipo de dato después de ':' pero se encontró {Describir(t)}.",
                enMismaLinea ? t : dosPuntos,
                "Tipos válidos: ENTERO, ENTERO_LARGO, DECIMAL(p, s), REAL, TEXTO(n), TEXTO_LARGO, CARACTER(n), BOOLEANO, FECHA, FECHAHORA, UUID.");

        // Un identificador se acepta como tipo; el análisis semántico verificará si existe.
        Avanzar();
        var tipo = new TipoNodo(t.Lexema, t.Tipo == TokenTipo.TipoDato, t.Linea, t.Columna);

        if (Es(TokenTipo.ParenAbre) && Actual.Linea == t.Linea)
        {
            Avanzar();
            tipo.Parametros.Add(ConsumirNumero());
            if (Es(TokenTipo.Coma))
            {
                Avanzar();
                tipo.Parametros.Add(ConsumirNumero());
            }
            Consumir(TokenTipo.ParenCierra, $"')' para cerrar {t.Lexema}(...)", "Ejemplos: TEXTO(100), DECIMAL(10, 2)");
        }

        return tipo;
    }

    private RestriccionNodo ParsearRestriccion()
    {
        var t = Avanzar();
        var tipo = t.Tipo switch
        {
            TokenTipo.Pk => TipoRestriccion.Pk,
            TokenTipo.Fk => TipoRestriccion.Fk,
            TokenTipo.Unico => TipoRestriccion.Unico,
            TokenTipo.NoNulo => TipoRestriccion.NoNulo,
            TokenTipo.Nulo => TipoRestriccion.Nulo,
            TokenTipo.Autoincremento => TipoRestriccion.Autoincremento,
            TokenTipo.Defecto => TipoRestriccion.Defecto,
            TokenTipo.Verificar => TipoRestriccion.Verificar,
            TokenTipo.EnBorrar => TipoRestriccion.EnBorrar,
            _ => TipoRestriccion.EnActualizar
        };
        var restriccion = new RestriccionNodo(tipo, t.Linea, t.Columna);

        switch (tipo)
        {
            // "FK" [ "(" IDENT [ "." IDENT ] ")" ]
            case TipoRestriccion.Fk:
                if (Es(TokenTipo.ParenAbre) && Actual.Linea == t.Linea)
                {
                    Avanzar();
                    restriccion.TablaReferenciada = ConsumirNombre("el nombre de la tabla referenciada", "Ejemplo: FK(Rol) o FK(Rol.Id)").Lexema;
                    if (Es(TokenTipo.Punto))
                    {
                        Avanzar();
                        restriccion.ColumnaReferenciada = ConsumirNombre("el nombre de la columna referenciada", "Ejemplo: FK(Rol.Id)").Lexema;
                    }
                    Consumir(TokenTipo.ParenCierra, "')' para cerrar FK(...)");
                }
                break;

            case TipoRestriccion.Defecto:
                restriccion.Valor = ParsearValor("DEFECTO");
                break;

            case TipoRestriccion.Verificar:
                Consumir(TokenTipo.ParenAbre, "'(' después de VERIFICAR", "Ejemplos: VERIFICAR(> 0), VERIFICAR(ENTRE 1 Y 10), VERIFICAR(EN (\"A\", \"B\"))");
                restriccion.Condicion = ParsearCondicion();
                Consumir(TokenTipo.ParenCierra, "')' para cerrar VERIFICAR(...)");
                break;

            case TipoRestriccion.EnBorrar:
            case TipoRestriccion.EnActualizar:
                restriccion.Accion = Actual.Tipo switch
                {
                    TokenTipo.Cascada => AccionReferencial.Cascada,
                    TokenTipo.Restringir => AccionReferencial.Restringir,
                    TokenTipo.Nulo => AccionReferencial.Nulo,
                    _ => throw Error(CatalogoErrores.AccionReferencialNoValida,
                        $"Después de {t.Lexema} se esperaba CASCADA, RESTRINGIR o NULO pero se encontró {Describir(Actual)}.", Actual,
                        SugerirMayusculas(Actual) ?? $"Ejemplo: {t.Lexema} CASCADA")
                };
                Avanzar();
                break;
        }

        return restriccion;
    }

    // condicion = operador valor | "ENTRE" valor "Y" valor | "EN" "(" valor { "," valor } ")"
    private CondicionNodo ParsearCondicion()
    {
        var t = Actual;
        if (PalabrasReservadas.EsOperador(t.Tipo))
        {
            Avanzar();
            var operador = t.Tipo == TokenTipo.Distinto ? "<>" : t.Lexema;
            var c = new CondicionNodo { Tipo = TipoCondicion.Comparacion, Operador = operador };
            c.Valores.Add(ParsearValor($"'{operador}'"));
            return c;
        }

        if (t.Tipo == TokenTipo.Entre)
        {
            Avanzar();
            var c = new CondicionNodo { Tipo = TipoCondicion.Entre };
            c.Valores.Add(ParsearValor("ENTRE"));
            Consumir(TokenTipo.Y, "Y entre los dos límites", "Ejemplo: VERIFICAR(ENTRE 0 Y 100)");
            c.Valores.Add(ParsearValor("Y"));
            return c;
        }

        if (t.Tipo == TokenTipo.En)
        {
            Avanzar();
            var c = new CondicionNodo { Tipo = TipoCondicion.En };
            Consumir(TokenTipo.ParenAbre, "'(' con la lista de valores", "Ejemplo: VERIFICAR(EN (\"ACTIVO\", \"INACTIVO\"))");
            c.Valores.Add(ParsearValor("EN"));
            while (Es(TokenTipo.Coma))
            {
                Avanzar();
                c.Valores.Add(ParsearValor(","));
            }
            Consumir(TokenTipo.ParenCierra, "')' para cerrar la lista de valores");
            return c;
        }

        throw Error(CatalogoErrores.CondicionNoValida,
            $"Condición de VERIFICAR no válida: se encontró {Describir(t)}.", t,
            "Use un operador (> >= < <= = <>), ENTRE a Y b, o EN (v1, v2).");
    }

    // valor = NUMERO | CADENA | "VERDADERO" | "FALSO" | "AHORA" | "NULO"
    private ValorNodo ParsearValor(string despuesDe)
    {
        var t = Actual;
        ValorNodo? valor = t.Tipo switch
        {
            TokenTipo.Numero => new ValorNodo(TipoValor.Numero, (decimal)t.Valor!, "", false, t.Linea, t.Columna),
            TokenTipo.Cadena => new ValorNodo(TipoValor.Cadena, 0, (string)t.Valor!, false, t.Linea, t.Columna),
            TokenTipo.Verdadero => new ValorNodo(TipoValor.Booleano, 0, "", true, t.Linea, t.Columna),
            TokenTipo.Falso => new ValorNodo(TipoValor.Booleano, 0, "", false, t.Linea, t.Columna),
            TokenTipo.Ahora => new ValorNodo(TipoValor.Ahora, 0, "", false, t.Linea, t.Columna),
            TokenTipo.Nulo => new ValorNodo(TipoValor.Nulo, 0, "", false, t.Linea, t.Columna),
            _ => null
        };

        if (valor is null)
            throw Error(CatalogoErrores.ValorNoValido, $"Se esperaba un valor después de {despuesDe} pero se encontró {Describir(t)}.", t,
                SugerirMayusculas(t) ?? "Valores: número, \"cadena\", VERDADERO, FALSO, AHORA o NULO.");

        Avanzar();
        return valor;
    }

    // ==================================================================
    // indice = "INDICE" IDENT "EN" IDENT "(" IDENT { "," IDENT } ")" [ "UNICO" ]
    // ==================================================================

    private IndiceNodo ParsearIndice()
    {
        var palabra = Consumir(TokenTipo.Indice, "INDICE");
        var nombre = ConsumirNombre("el nombre del índice", "Ejemplo: INDICE IX_Usuario_Email EN Usuario(Email)");
        Consumir(TokenTipo.En, "EN después del nombre del índice", "Ejemplo: INDICE IX_Usuario_Email EN Usuario(Email)");
        var tabla = ConsumirNombre("el nombre de la tabla del índice");
        var indice = new IndiceNodo(nombre.Lexema, tabla.Lexema, palabra.Linea, palabra.Columna);
        Consumir(TokenTipo.ParenAbre, "'(' con las columnas del índice");
        ListaDeNombres(indice.Columnas, "el nombre de una columna");
        var cierre = Consumir(TokenTipo.ParenCierra, "')' para cerrar la lista de columnas");
        if (Es(TokenTipo.Unico) && Actual.Linea == cierre.Linea)
        {
            Avanzar();
            indice.Unico = true;
        }
        return indice;
    }

    // ==================================================================
    // Utilidades del parser
    // ==================================================================

    private Token Actual => _tokens[_posicion];

    private Token Anterior => _tokens[Math.Max(0, _posicion - 1)];

    private Token Siguiente => _tokens[Math.Min(_posicion + 1, _tokens.Count - 1)];

    private bool Es(TokenTipo tipo) => Actual.Tipo == tipo;

    private bool EsInicioDeBloque() =>
        Es(TokenTipo.Tabla) || Es(TokenTipo.Indice) || Es(TokenTipo.BaseDatos);

    /// <summary>PK( o UNICO( al inicio de un elemento: restricción de tabla.</summary>
    private bool EsRestriccionDeTabla() =>
        (Es(TokenTipo.Pk) || Es(TokenTipo.Unico)) && Siguiente.Tipo == TokenTipo.ParenAbre;

    private Token Avanzar()
    {
        var actual = Actual;
        if (!Es(TokenTipo.FinArchivo)) _posicion++;
        return actual;
    }

    private Token Consumir(TokenTipo tipo, string descripcion, string? sugerencia = null)
    {
        if (Es(tipo)) return Avanzar();
        throw Error(CatalogoErrores.TokenInesperado, $"Se esperaba {descripcion} pero se encontró {Describir(Actual)}.", Actual, sugerencia);
    }

    private Token ConsumirNombre(string que, string? sugerencia = null)
    {
        if (Es(TokenTipo.Identificador)) return Avanzar();

        if (PalabrasReservadas.EsPalabraReservada(Actual.Tipo))
            throw Error(CatalogoErrores.PalabraReservadaComoNombre,
                $"'{Actual.Lexema}' es una palabra reservada y no puede usarse como {que}.", Actual,
                "Elija otro nombre (por ejemplo 'Fecha' → 'FechaRegistro', 'Tabla' → 'TablaDatos').");

        throw Error(CatalogoErrores.TokenInesperado, $"Se esperaba {que} pero se encontró {Describir(Actual)}.", Actual, sugerencia);
    }

    private void ListaDeNombres(List<(string Nombre, int Linea, int Columna)> destino, string que)
    {
        var t = ConsumirNombre(que);
        destino.Add((t.Lexema, t.Linea, t.Columna));
        while (Es(TokenTipo.Coma))
        {
            Avanzar();
            t = ConsumirNombre(que);
            destino.Add((t.Lexema, t.Linea, t.Columna));
        }
    }

    private decimal ConsumirNumero() =>
        (decimal)Consumir(TokenTipo.Numero, "un número").Valor!;

    private void CerrarBloque(Token llaveAbre, string bloque)
    {
        if (Es(TokenTipo.LlaveCierra))
        {
            Avanzar();
            return;
        }

        ErrorSinLanzar(CatalogoErrores.BloqueSinCerrar,
            $"Falta '}}' para cerrar {bloque} (abierto en la línea {llaveAbre.Linea}); se encontró {Describir(Actual)}.",
            Actual.Linea, Actual.Columna, "Agregue la llave de cierre '}'.");
    }

    private ErrorSintactico Error(string codigo, string mensaje, Token token, string? sugerencia = null)
    {
        _diagnosticos.Error(codigo, FaseCompilacion.Sintactico, mensaje, token.Linea, token.Columna, sugerencia);
        return new ErrorSintactico();
    }

    private void ErrorSinLanzar(string codigo, string mensaje, int linea, int columna, string? sugerencia = null) =>
        _diagnosticos.Error(codigo, FaseCompilacion.Sintactico, mensaje, linea, columna, sugerencia);

    /// <summary>Sugiere la palabra reservada correcta cuando solo difiere en mayúsculas.</summary>
    private static string? SugerirMayusculas(Token token)
    {
        if (token.Tipo != TokenTipo.Identificador) return null;
        var palabra = PalabrasReservadas.BuscarSinDistinguirMayusculas(token.Lexema);
        if (palabra is not null) return $"¿Quiso escribir '{palabra}'? Las palabras reservadas van en MAYÚSCULAS.";
        return EquivalenciasSql.TryGetValue(token.Lexema, out var equivalente) ? $"En EsquemaDSL se escribe '{equivalente}'." : null;
    }

    /// <summary>Recuperación: descarta tokens hasta la siguiente columna, restricción de tabla o cierre.</summary>
    private void SincronizarColumna()
    {
        while (!Es(TokenTipo.FinArchivo) && !Es(TokenTipo.LlaveCierra) && !EsInicioDeBloque())
        {
            if (Es(TokenTipo.Identificador) && Siguiente.Tipo == TokenTipo.DosPuntos) return;
            if (EsRestriccionDeTabla() && Actual.Linea != Anterior.Linea) return;
            Avanzar();
        }
    }

    /// <summary>Recuperación: descarta tokens hasta el siguiente BASEDATOS, TABLA o INDICE.</summary>
    private void SincronizarNivelSuperior()
    {
        while (!Es(TokenTipo.FinArchivo) && !EsInicioDeBloque()) Avanzar();
    }

    private static string Describir(Token t) => t.Tipo switch
    {
        TokenTipo.FinArchivo => "el fin del archivo",
        TokenTipo.Cadena => $"la cadena {t.Lexema}",
        TokenTipo.Numero => $"el número {t.Lexema}",
        TokenTipo.Identificador => $"el identificador '{t.Lexema}'",
        _ => $"'{t.Lexema}'"
    };
}

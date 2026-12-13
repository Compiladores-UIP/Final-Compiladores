namespace CompiladorEsquemasBD.Core.Errores;

/// <summary>Entrada del catálogo de códigos de diagnóstico.</summary>
public sealed record EntradaCatalogo(string Codigo, FaseCompilacion Fase, Severidad Severidad, string Descripcion);

/// <summary>
/// Catálogo único de códigos de error y advertencia del compilador.
/// LEX = léxico, SIN = sintáctico, SEM = semántico, ADV = advertencia, GEN = generación.
/// </summary>
public static class CatalogoErrores
{
    // ---------------- Léxico ----------------
    public const string CaracterNoValido = "LEX001";
    public const string CadenaSinCerrar = "LEX002";
    public const string ComentarioSinCerrar = "LEX003";
    public const string NumeroMalFormado = "LEX004";
    public const string EscapeNoValido = "LEX005";
    public const string IdentificadorLargo = "LEX006";
    public const string IdentificadorNoAscii = "LEX007";

    // ---------------- Sintáctico ----------------
    public const string TokenInesperado = "SIN001";
    public const string SeEsperabaTipo = "SIN002";
    public const string BloqueSinCerrar = "SIN003";
    public const string RestriccionDesconocida = "SIN004";
    public const string BaseDatosDuplicadaOFueraDeLugar = "SIN005";
    public const string InstruccionNoValida = "SIN006";
    public const string OpcionBdDesconocida = "SIN007";
    public const string ValorNoValido = "SIN008";
    public const string CondicionNoValida = "SIN009";
    public const string PalabraReservadaComoNombre = "SIN010";
    public const string AccionReferencialNoValida = "SIN011";

    // ---------------- Semántico ----------------
    public const string TablaDuplicada = "SEM001";
    public const string ColumnaDuplicada = "SEM002";
    public const string TipoNoReconocido = "SEM003";
    public const string SinLlavePrimaria = "SEM004";
    public const string VariasLlavesPrimarias = "SEM005";
    public const string TipoNoAdmiteLlavePrimaria = "SEM006";
    public const string ParametrosDeTipoInvalidos = "SEM007";
    public const string TablaReferenciadaInexistente = "SEM008";
    public const string ColumnaReferenciadaInvalida = "SEM009";
    public const string TiposIncompatiblesFk = "SEM010";
    public const string FkNoInferible = "SEM011";
    public const string AutoincrementoInvalido = "SEM012";
    public const string RestriccionDuplicada = "SEM013";
    public const string RestriccionesContradictorias = "SEM014";
    public const string DefectoIncompatible = "SEM015";
    public const string VerificarIncompatible = "SEM016";
    public const string AccionSinFk = "SEM017";
    public const string UnicoNoPermitido = "SEM018";
    public const string ColumnaInexistenteEnRestriccion = "SEM019";
    public const string IndiceInvalido = "SEM020";
    public const string NombreDemasiadoLargo = "SEM021";
    public const string TablaSinColumnas = "SEM022";
    public const string ProgramaSinTablas = "SEM023";
    public const string OpcionBdDuplicada = "SEM024";

    // ---------------- Advertencias ----------------
    public const string SinDeclaracionBaseDatos = "ADV001";
    public const string FkInferida = "ADV002";
    public const string TextoSinLongitud = "ADV003";
    public const string PalabraReservadaSql = "ADV004";
    public const string RestriccionRedundante = "ADV005";
    public const string DependenciaCircular = "ADV006";
    public const string LongitudFkDistinta = "ADV007";
    public const string IndiceRedundante = "ADV008";

    // ---------------- Generación ----------------
    public const string ErrorInternoGeneracion = "GEN001";

    public static IReadOnlyList<EntradaCatalogo> Entradas { get; } = new List<EntradaCatalogo>
    {
        new(CaracterNoValido, FaseCompilacion.Lexico, Severidad.Error, "Carácter que no pertenece al alfabeto del lenguaje (por ejemplo @, #, ;)."),
        new(CadenaSinCerrar, FaseCompilacion.Lexico, Severidad.Error, "Literal de cadena sin comilla de cierre antes del fin de línea."),
        new(ComentarioSinCerrar, FaseCompilacion.Lexico, Severidad.Error, "Comentario /* ... sin el cierre */."),
        new(NumeroMalFormado, FaseCompilacion.Lexico, Severidad.Error, "Número con formato inválido (por ejemplo 12. o 3abc)."),
        new(EscapeNoValido, FaseCompilacion.Lexico, Severidad.Error, "Secuencia de escape no admitida dentro de una cadena."),
        new(IdentificadorLargo, FaseCompilacion.Lexico, Severidad.Error, "Identificador de más de 128 caracteres."),
        new(IdentificadorNoAscii, FaseCompilacion.Lexico, Severidad.Error, "Identificador con letras fuera de ASCII (ñ, tildes)."),

        new(TokenInesperado, FaseCompilacion.Sintactico, Severidad.Error, "Se encontró un token distinto al que exige la gramática."),
        new(SeEsperabaTipo, FaseCompilacion.Sintactico, Severidad.Error, "Falta el tipo de dato después de ':' en una columna."),
        new(BloqueSinCerrar, FaseCompilacion.Sintactico, Severidad.Error, "Bloque { ... } sin la llave de cierre."),
        new(RestriccionDesconocida, FaseCompilacion.Sintactico, Severidad.Error, "Palabra no reconocida como restricción de columna."),
        new(BaseDatosDuplicadaOFueraDeLugar, FaseCompilacion.Sintactico, Severidad.Error, "Más de un BASEDATOS o BASEDATOS después de una TABLA."),
        new(InstruccionNoValida, FaseCompilacion.Sintactico, Severidad.Error, "En el nivel superior solo se permiten BASEDATOS, TABLA e INDICE."),
        new(OpcionBdDesconocida, FaseCompilacion.Sintactico, Severidad.Error, "Opción no válida dentro del bloque BASEDATOS."),
        new(ValorNoValido, FaseCompilacion.Sintactico, Severidad.Error, "Se esperaba un valor: número, cadena, VERDADERO, FALSO, AHORA o NULO."),
        new(CondicionNoValida, FaseCompilacion.Sintactico, Severidad.Error, "VERIFICAR mal formado: se esperaba un operador, ENTRE o EN."),
        new(PalabraReservadaComoNombre, FaseCompilacion.Sintactico, Severidad.Error, "Palabra reservada del lenguaje usada como nombre."),
        new(AccionReferencialNoValida, FaseCompilacion.Sintactico, Severidad.Error, "EN_BORRAR / EN_ACTUALIZAR requiere CASCADA, RESTRINGIR o NULO."),

        new(TablaDuplicada, FaseCompilacion.Semantico, Severidad.Error, "Dos tablas con el mismo nombre."),
        new(ColumnaDuplicada, FaseCompilacion.Semantico, Severidad.Error, "Dos columnas con el mismo nombre en una tabla."),
        new(TipoNoReconocido, FaseCompilacion.Semantico, Severidad.Error, "Tipo de dato que no existe en el lenguaje."),
        new(SinLlavePrimaria, FaseCompilacion.Semantico, Severidad.Error, "Tabla sin columna PK ni restricción PK(...)."),
        new(VariasLlavesPrimarias, FaseCompilacion.Semantico, Severidad.Error, "Varias columnas PK o PK de columna junto con PK(...)."),
        new(TipoNoAdmiteLlavePrimaria, FaseCompilacion.Semantico, Severidad.Error, "Tipos que no pueden ser llave primaria (TEXTO_LARGO, REAL, BOOLEANO)."),
        new(ParametrosDeTipoInvalidos, FaseCompilacion.Semantico, Severidad.Error, "Longitud, precisión o escala inválidas, o parámetros en un tipo que no los admite."),
        new(TablaReferenciadaInexistente, FaseCompilacion.Semantico, Severidad.Error, "FK(X) apunta a una tabla que no existe."),
        new(ColumnaReferenciadaInvalida, FaseCompilacion.Semantico, Severidad.Error, "La columna referenciada no existe o no es PK ni UNICO."),
        new(TiposIncompatiblesFk, FaseCompilacion.Semantico, Severidad.Error, "El tipo de la llave foránea no coincide con la columna referenciada."),
        new(FkNoInferible, FaseCompilacion.Semantico, Severidad.Error, "FK sin tabla y el nombre de la columna no permite deducirla (TablaId)."),
        new(AutoincrementoInvalido, FaseCompilacion.Semantico, Severidad.Error, "AUTOINCREMENTO solo en una PK simple de tipo ENTERO o ENTERO_LARGO."),
        new(RestriccionDuplicada, FaseCompilacion.Semantico, Severidad.Error, "La misma restricción aparece dos veces en una columna."),
        new(RestriccionesContradictorias, FaseCompilacion.Semantico, Severidad.Error, "Restricciones incompatibles (NULO con NO_NULO, PK con NULO...)."),
        new(DefectoIncompatible, FaseCompilacion.Semantico, Severidad.Error, "El valor de DEFECTO no es del tipo de la columna o no cabe en ella."),
        new(VerificarIncompatible, FaseCompilacion.Semantico, Severidad.Error, "La condición de VERIFICAR no es compatible con el tipo o es incoherente."),
        new(AccionSinFk, FaseCompilacion.Semantico, Severidad.Error, "EN_BORRAR o EN_ACTUALIZAR en una columna que no es FK."),
        new(UnicoNoPermitido, FaseCompilacion.Semantico, Severidad.Error, "UNICO no se permite en TEXTO_LARGO ni en BOOLEANO."),
        new(ColumnaInexistenteEnRestriccion, FaseCompilacion.Semantico, Severidad.Error, "PK(...), UNICO(...) o INDICE usan una columna que no existe."),
        new(IndiceInvalido, FaseCompilacion.Semantico, Severidad.Error, "Índice sobre una tabla inexistente o con nombre repetido."),
        new(NombreDemasiadoLargo, FaseCompilacion.Semantico, Severidad.Error, "Nombre de más de 63 caracteres (límite de PostgreSQL)."),
        new(TablaSinColumnas, FaseCompilacion.Semantico, Severidad.Error, "Tabla declarada sin columnas."),
        new(ProgramaSinTablas, FaseCompilacion.Semantico, Severidad.Error, "El programa no define ninguna TABLA."),
        new(OpcionBdDuplicada, FaseCompilacion.Semantico, Severidad.Error, "La misma opción aparece dos veces en BASEDATOS."),

        new(SinDeclaracionBaseDatos, FaseCompilacion.Semantico, Severidad.Advertencia, "No hay bloque BASEDATOS; se usa el nombre MiBaseDatos."),
        new(FkInferida, FaseCompilacion.Semantico, Severidad.Advertencia, "FK sin destino: se dedujo la tabla a partir del nombre de la columna."),
        new(TextoSinLongitud, FaseCompilacion.Semantico, Severidad.Advertencia, "TEXTO sin longitud: se usa TEXTO(255)."),
        new(PalabraReservadaSql, FaseCompilacion.Semantico, Severidad.Advertencia, "Nombre reservado en SQL (User, Order...): se delimita en cada motor."),
        new(RestriccionRedundante, FaseCompilacion.Semantico, Severidad.Advertencia, "NO_NULO o UNICO en una PK es redundante."),
        new(DependenciaCircular, FaseCompilacion.Semantico, Severidad.Advertencia, "Llaves foráneas en ciclo: se crean al final con ALTER TABLE."),
        new(LongitudFkDistinta, FaseCompilacion.Semantico, Severidad.Advertencia, "La FK de texto tiene distinta longitud que la columna referenciada."),
        new(IndiceRedundante, FaseCompilacion.Semantico, Severidad.Advertencia, "El índice repite las columnas de la PK o de un UNICO."),

        new(ErrorInternoGeneracion, FaseCompilacion.Generacion, Severidad.Error, "Fallo inesperado al generar los scripts."),
    };

    public static string Describir(string codigo) =>
        Entradas.FirstOrDefault(e => e.Codigo == codigo)?.Descripcion ?? codigo;
}

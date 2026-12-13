using CompiladorEsquemasBD.Core.Errores;
using CompiladorEsquemasBD.Core.Modelo;
using CompiladorEsquemasBD.Core.Semantico;
using static CompiladorEsquemasBD.Tests.Utilidades;

namespace CompiladorEsquemasBD.Tests;

/// <summary>Pruebas de la fase 3: análisis semántico, tabla de símbolos y modelo intermedio.</summary>
public class AnalizadorSemanticoTests
{
    [Theory]
    [InlineData("TABLA A { Id: ENTERO PK } TABLA a { Id: ENTERO PK }", CatalogoErrores.TablaDuplicada)]
    [InlineData("TABLA A { Id: ENTERO PK Nombre: TEXTO(10) nombre: TEXTO(10) }", CatalogoErrores.ColumnaDuplicada)]
    [InlineData("TABLA A { Id: ENTERO PK Nombre: VARCHAR }", CatalogoErrores.TipoNoReconocido)]
    [InlineData("TABLA A { Nombre: TEXTO(10) }", CatalogoErrores.SinLlavePrimaria)]
    [InlineData("TABLA A { X: ENTERO PK Y2: ENTERO PK }", CatalogoErrores.VariasLlavesPrimarias)]
    [InlineData("TABLA A { X: ENTERO PK Y2: ENTERO PK(X, Y2) }", CatalogoErrores.VariasLlavesPrimarias)]
    [InlineData("TABLA A { Activo: BOOLEANO PK }", CatalogoErrores.TipoNoAdmiteLlavePrimaria)]
    [InlineData("TABLA A { Id: ENTERO PK Nombre: TEXTO(0) }", CatalogoErrores.ParametrosDeTipoInvalidos)]
    [InlineData("TABLA A { Id: ENTERO PK Nombre: TEXTO(5000) }", CatalogoErrores.ParametrosDeTipoInvalidos)]
    [InlineData("TABLA A { Id: ENTERO PK Precio: DECIMAL(40, 2) }", CatalogoErrores.ParametrosDeTipoInvalidos)]
    [InlineData("TABLA A { Id: ENTERO(5) PK }", CatalogoErrores.ParametrosDeTipoInvalidos)]
    [InlineData("TABLA A { Id: ENTERO PK BId: ENTERO FK(B) }", CatalogoErrores.TablaReferenciadaInexistente)]
    [InlineData("TABLA B { Id: ENTERO PK Correo: TEXTO(50) } TABLA A { Id: ENTERO PK C: TEXTO(50) FK(B.Correo) }", CatalogoErrores.ColumnaReferenciadaInvalida)]
    [InlineData("TABLA B { Id: ENTERO PK } TABLA A { Id: ENTERO PK C: ENTERO FK(B.Codigo) }", CatalogoErrores.ColumnaReferenciadaInvalida)]
    [InlineData("TABLA B { Id: ENTERO PK } TABLA A { Id: ENTERO PK BId: ENTERO_LARGO FK(B) }", CatalogoErrores.TiposIncompatiblesFk)]
    [InlineData("TABLA A { Id: ENTERO PK Responsable: ENTERO FK }", CatalogoErrores.FkNoInferible)]
    [InlineData("TABLA A { Id: TEXTO(10) PK AUTOINCREMENTO }", CatalogoErrores.AutoincrementoInvalido)]
    [InlineData("TABLA A { Id: ENTERO PK Orden: ENTERO AUTOINCREMENTO }", CatalogoErrores.AutoincrementoInvalido)]
    [InlineData("TABLA A { Id: ENTERO PK Nombre: TEXTO(10) NO_NULO NO_NULO }", CatalogoErrores.RestriccionDuplicada)]
    [InlineData("TABLA A { Id: ENTERO PK Nombre: TEXTO(10) NULO NO_NULO }", CatalogoErrores.RestriccionesContradictorias)]
    [InlineData("TABLA A { Id: ENTERO PK NULO }", CatalogoErrores.RestriccionesContradictorias)]
    [InlineData("TABLA B { Id: ENTERO PK } TABLA A { Id: ENTERO PK BId: ENTERO NO_NULO FK(B) EN_BORRAR NULO }", CatalogoErrores.RestriccionesContradictorias)]
    [InlineData("TABLA A { Id: ENTERO PK Stock: ENTERO DEFECTO \"diez\" }", CatalogoErrores.DefectoIncompatible)]
    [InlineData("TABLA A { Id: ENTERO PK Codigo: TEXTO(3) DEFECTO \"ABCDE\" }", CatalogoErrores.DefectoIncompatible)]
    [InlineData("TABLA A { Id: ENTERO PK Precio: DECIMAL(5, 2) DEFECTO 12345 }", CatalogoErrores.DefectoIncompatible)]
    [InlineData("TABLA A { Id: ENTERO PK Alta: FECHA DEFECTO \"ayer\" }", CatalogoErrores.DefectoIncompatible)]
    [InlineData("TABLA A { Id: ENTERO PK Nombre: TEXTO(10) NO_NULO DEFECTO NULO }", CatalogoErrores.DefectoIncompatible)]
    [InlineData("TABLA A { Id: ENTERO PK Edad: ENTERO VERIFICAR(ENTRE 99 Y 1) }", CatalogoErrores.VerificarIncompatible)]
    [InlineData("TABLA A { Id: ENTERO PK Edad: ENTERO VERIFICAR(> \"diez\") }", CatalogoErrores.VerificarIncompatible)]
    [InlineData("TABLA A { Id: ENTERO PK Activo: BOOLEANO VERIFICAR(= VERDADERO) }", CatalogoErrores.VerificarIncompatible)]
    [InlineData("TABLA A { Id: ENTERO PK Fecha2: FECHA VERIFICAR(<= AHORA) }", CatalogoErrores.VerificarIncompatible)]
    [InlineData("TABLA A { Id: ENTERO PK Estado: TEXTO(5) VERIFICAR(EN (\"A\", \"A\")) }", CatalogoErrores.VerificarIncompatible)]
    [InlineData("TABLA A { Id: ENTERO PK BId: ENTERO EN_BORRAR CASCADA }", CatalogoErrores.AccionSinFk)]
    [InlineData("TABLA A { Id: ENTERO PK Detalle: TEXTO_LARGO UNICO }", CatalogoErrores.UnicoNoPermitido)]
    [InlineData("TABLA A { Id: ENTERO PK Correo: TEXTO(1000) UNICO }", CatalogoErrores.UnicoNoPermitido)]
    [InlineData("TABLA A { X: ENTERO PK(X, Z) }", CatalogoErrores.ColumnaInexistenteEnRestriccion)]
    [InlineData("TABLA A { Id: ENTERO PK } INDICE IX EN A(Nombre)", CatalogoErrores.ColumnaInexistenteEnRestriccion)]
    [InlineData("TABLA A { Id: ENTERO PK } INDICE IX EN B(Id)", CatalogoErrores.IndiceInvalido)]
    [InlineData("TABLA A { Id: ENTERO PK N: ENTERO } INDICE IX EN A(N) INDICE IX EN A(N)", CatalogoErrores.IndiceInvalido)]
    [InlineData("TABLA Nombre_de_tabla_extremadamente_largo_que_supera_el_limite_de_postgres_xx { Id: ENTERO PK }", CatalogoErrores.NombreDemasiadoLargo)]
    [InlineData("TABLA A { }", CatalogoErrores.TablaSinColumnas)]
    [InlineData("BASEDATOS X", CatalogoErrores.ProgramaSinTablas)]
    [InlineData("BASEDATOS X { MOTOR MYSQL MOTOR SQLITE } TABLA A { Id: ENTERO PK }", CatalogoErrores.OpcionBdDuplicada)]
    public void DetectaCadaErrorSemantico(string fuente, string codigoEsperado)
    {
        var resultado = Compilar(fuente);

        Assert.Contains(codigoEsperado, CodigosDeError(resultado));
        Assert.False(resultado.Exitosa);
        Assert.Null(resultado.Modelo);
        Assert.Empty(resultado.Archivos);
    }

    [Theory]
    [InlineData("TABLA A { Id: ENTERO PK }", CatalogoErrores.SinDeclaracionBaseDatos)]
    [InlineData("TABLA Rol { Id: ENTERO PK } TABLA U { Id: ENTERO PK RolId: ENTERO FK }", CatalogoErrores.FkInferida)]
    [InlineData("TABLA A { Id: ENTERO PK Nombre: TEXTO }", CatalogoErrores.TextoSinLongitud)]
    [InlineData("TABLA User { Id: ENTERO PK }", CatalogoErrores.PalabraReservadaSql)]
    [InlineData("TABLA A { Id: ENTERO PK NO_NULO }", CatalogoErrores.RestriccionRedundante)]
    [InlineData("TABLA A { Id: ENTERO PK BId: ENTERO FK(B) } TABLA B { Id: ENTERO PK AId: ENTERO FK(A) }", CatalogoErrores.DependenciaCircular)]
    [InlineData("TABLA B { Codigo: TEXTO(10) PK } TABLA A { Id: ENTERO PK C: TEXTO(20) FK(B) }", CatalogoErrores.LongitudFkDistinta)]
    [InlineData("TABLA A { Id: ENTERO PK } INDICE IX EN A(Id)", CatalogoErrores.IndiceRedundante)]
    public void LasAdvertenciasNoImpidenLaCompilacion(string fuente, string advertenciaEsperada)
    {
        var resultado = Compilar(fuente);

        Assert.Contains(advertenciaEsperada, CodigosDeAdvertencia(resultado));
        Assert.True(resultado.Exitosa, string.Join("\n", resultado.Diagnosticos));
    }

    [Fact]
    public void ElTipoDesconocidoSugiereElTipoCorrecto()
    {
        var error = Compilar("TABLA A { Id: ENTERO PK Alta: DATETIME }").Diagnosticos.First(d => d.Codigo == CatalogoErrores.TipoNoReconocido);

        Assert.Contains("FECHAHORA", error.Sugerencia);
    }

    [Fact]
    public void UsarUnaTablaComoTipoSugiereUnaLlaveForanea()
    {
        var error = Compilar("TABLA Rol { Id: ENTERO PK } TABLA Usuario { Id: ENTERO PK Rol: Rol }")
            .Diagnosticos.First(d => d.Codigo == CatalogoErrores.TipoNoReconocido);

        Assert.Contains("FK(Rol)", error.Sugerencia);
    }

    [Fact]
    public void LaTablaReferenciadaMalEscritaSugiereLaCorrecta()
    {
        var error = Compilar("TABLA Cliente { Id: ENTERO PK } TABLA Pedido { Id: ENTERO PK C: ENTERO FK(Clientes) }")
            .Diagnosticos.First(d => d.Codigo == CatalogoErrores.TablaReferenciadaInexistente);

        Assert.Contains("Cliente", error.Sugerencia);
    }

    [Fact]
    public void PermiteReferenciasHaciaTablasDeclaradasDespues()
    {
        var resultado = Compilar("TABLA Usuario { Id: ENTERO PK RolId: ENTERO FK(Rol) } TABLA Rol { Id: ENTERO PK }");

        Assert.True(resultado.Exitosa);
        var fk = Assert.Single(resultado.Modelo!.LlavesForaneas);
        Assert.Equal("Rol", fk.TablaDestino.Nombre);
        Assert.Equal("Id", fk.ColumnaDestino.Nombre);
        Assert.Equal(new[] { "Rol", "Usuario" }, resultado.Modelo.OrdenCreacion.Select(t => t.Nombre));
    }

    [Fact]
    public void InfiereLaFkComoEnLaInfografia()
    {
        var resultado = Compilar("TABLA Usuario { Id: ENTERO PK RolId: ENTERO FK } TABLA Rol { Id: ENTERO PK }");

        var fk = Assert.Single(resultado.Modelo!.LlavesForaneas);
        Assert.True(fk.Inferida);
        Assert.Equal("FK_Usuario_Rol_RolId", fk.Nombre);
    }

    [Fact]
    public void LlenaLaTablaDeSimbolosConAmbitos()
    {
        var tabla = Compilar(Utilidades.ProgramaBase).TablaSimbolos!;

        Assert.Equal(3, tabla.Ambitos.Count); // global + Categoria + Producto
        Assert.Equal(CategoriaSimbolo.Tabla, tabla.Global.BuscarLocal("Producto")!.Categoria);
        Assert.Equal(CategoriaSimbolo.Indice, tabla.Global.BuscarLocal("idx:IX_Producto_Nombre")!.Categoria);

        var ambito = tabla.ObtenerAmbito("Tabla Producto")!;
        var categoria = ambito.BuscarLocal("categoriaid")!; // las búsquedas no distinguen mayúsculas
        Assert.Contains("FK → Categoria.Id", categoria.Atributos);
        Assert.Contains("PK", ambito.BuscarLocal("Id")!.Atributos);
        Assert.NotNull(ambito.Buscar("Categoria")); // sube al ámbito global
    }

    [Fact]
    public void ConstruyeElModeloIntermedioConTiposYValoresPorDefecto()
    {
        var modelo = Compilar("BASEDATOS Demo { MOTOR POSTGRESQL } TABLA A { Id: ENTERO PK\n Nombre: TEXTO\n Codigo: CARACTER\n Precio: DECIMAL }").Modelo!;

        Assert.Equal(MotorBd.PostgreSql, modelo.MotorPreferido);
        var t = Assert.Single(modelo.Tablas);
        Assert.Equal(255, t.BuscarColumna("Nombre")!.Longitud);
        Assert.Equal(1, t.BuscarColumna("Codigo")!.Longitud);
        Assert.Equal("DECIMAL(18, 2)", t.BuscarColumna("Precio")!.TipoDsl);
        Assert.True(t.BuscarColumna("Id")!.NoNulo);
    }

    [Fact]
    public void DetectaTablaIntermediaYCardinalidad()
    {
        var modelo = Compilar("""
            TABLA Estudiante { Id: ENTERO PK }
            TABLA Curso { Id: ENTERO PK }
            TABLA Matricula {
                EstudianteId: ENTERO FK(Estudiante)
                CursoId: ENTERO FK(Curso)
                PK(EstudianteId, CursoId)
            }
            TABLA Perfil { EstudianteId: ENTERO PK FK(Estudiante) }
            """).Modelo!;

        Assert.True(modelo.BuscarTabla("Matricula")!.EsTablaIntermedia);
        Assert.Equal("1:N", modelo.BuscarTabla("Matricula")!.LlavesForaneas[0].Cardinalidad);
        Assert.Equal("1:1", modelo.BuscarTabla("Perfil")!.LlavesForaneas[0].Cardinalidad);
    }

    [Fact]
    public void OrdenaLasTablasYSoloMarcaEnCicloLasQueLoForman()
    {
        var resultado = Compilar("""
            TABLA Departamento { Id: ENTERO PK JefeId: ENTERO FK(Empleado) }
            TABLA Empleado { Id: ENTERO PK DepartamentoId: ENTERO FK(Departamento) }
            TABLA Proyecto { Id: ENTERO PK DepartamentoId: ENTERO FK(Departamento) }
            """);

        Assert.True(resultado.Modelo!.TieneCiclos);
        var aviso = resultado.Diagnosticos.Single(d => d.Codigo == CatalogoErrores.DependenciaCircular);
        Assert.Contains("Departamento y Empleado", aviso.Mensaje);
        Assert.DoesNotContain("Proyecto", aviso.Mensaje);
        Assert.Equal("Proyecto", resultado.Modelo.OrdenCreacion.Last().Nombre);
    }

    [Fact]
    public void ElSemanticoNoSeEjecutaSiHayErroresSintacticos()
    {
        var resultado = Compilar("TABLA A { Id ENTERO Nombre: VARCHAR }");

        Assert.DoesNotContain(resultado.Diagnosticos, d => d.Fase == FaseCompilacion.Semantico);
        Assert.Null(resultado.TablaSimbolos);
    }

    [Fact]
    public void LosNombresDeRestriccionLargosSeRecortanA63()
    {
        var nombre = Nombres.Restriccion("FK", new string('A', 40), new string('B', 40), "ColumnaId");

        Assert.True(nombre.Length <= 63);
        Assert.StartsWith("FK_", nombre);
    }
}

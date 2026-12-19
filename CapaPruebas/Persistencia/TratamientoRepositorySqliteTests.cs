namespace ProyectoOdontologia.Tests.Persistencia;

using CapaDominio.Entidades;
using CapaInfraestructura.Persistencia;
using Dapper;

public class TratamientoRepositorySqliteTests
{
    private static async Task<Insumo> CrearInsumoAsync(InsumoRepositorySqlite repositorio, string nombre)
    {
        Insumo insumo = new Insumo(0, nombre, CategoriaInsumo.Anestesia, 100);
        await repositorio.AgregarInsumo(insumo);
        return insumo;
    }

    [Fact]
    public async Task AgregarTratamiento_TratamientoConInsumos_PersisteDuracionCostoEInsumos()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();

        int idInsumoUno;
        int idInsumoDos;

        await using (UnitOfWorkSqlite preparacion = baseDeDatos.CrearUnitOfWork())
        {
            InsumoRepositorySqlite insumosRepositorio = new InsumoRepositorySqlite(preparacion);
            Insumo insumoUno = await CrearInsumoAsync(insumosRepositorio, "Insumo Uno");
            Insumo insumoDos = await CrearInsumoAsync(insumosRepositorio, "Insumo Dos");
            idInsumoUno = insumoUno.Id;
            idInsumoDos = insumoDos.Id;
        }

        List<TratamientoInsumo> insumos = new List<TratamientoInsumo>
        {
            new TratamientoInsumo(0, idInsumoUno, 3),
            new TratamientoInsumo(0, idInsumoDos, 5)
        };

        Tratamiento tratamiento = new Tratamiento(
            0,
            "Endodoncia",
            8000.50m,
            insumos,
            TimeSpan.FromMinutes(75));

        await using (UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork())
        {
            TratamientoRepositorySqlite repositorio = new TratamientoRepositorySqlite(unitOfWork);
            await repositorio.AgregarTratamiento(tratamiento);
        }

        await using UnitOfWorkSqlite verificacion = baseDeDatos.CrearUnitOfWork();
        TratamientoRepositorySqlite repositorioVerificacion = new TratamientoRepositorySqlite(verificacion);

        // Act
        Tratamiento? recuperado = await repositorioVerificacion.ObtenerTratamientoPorIdAsync(tratamiento.Id);

        // Assert
        Assert.True(tratamiento.Id > 0);
        Assert.NotNull(recuperado);
        Assert.Equal("Endodoncia", recuperado!.Descripcion);
        Assert.Equal(8000.50m, recuperado.Costo);
        Assert.Equal(TimeSpan.FromMinutes(75), recuperado.DuracionEstimada);
        Assert.Equal(2, recuperado.InsumosRequeridos.Count);
        Assert.Contains(recuperado.InsumosRequeridos, i => i.InsumoId == idInsumoUno && i.CantidadUsada == 3);
        Assert.Contains(recuperado.InsumosRequeridos, i => i.InsumoId == idInsumoDos && i.CantidadUsada == 5);
    }

    [Fact]
    public async Task AgregarTratamiento_AsignaElIdRealALosInsumosEnMemoriaYPersistidos()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        TratamientoRepositorySqlite repositorio = new TratamientoRepositorySqlite(unitOfWork);
        InsumoRepositorySqlite insumosRepositorio = new InsumoRepositorySqlite(unitOfWork);

        Insumo insumo = await CrearInsumoAsync(insumosRepositorio, "Resina");

        Tratamiento tratamiento = new Tratamiento(
            0,
            "Obturacion",
            4500m,
            new List<TratamientoInsumo> { new TratamientoInsumo(0, insumo.Id, 4) },
            TimeSpan.FromMinutes(45));

        // Act
        await repositorio.AgregarTratamiento(tratamiento);

        // Assert
        Assert.True(tratamiento.Id > 0);

        foreach (TratamientoInsumo detalle in tratamiento.InsumosRequeridos)
        {
            Assert.Equal(tratamiento.Id, detalle.TratamientoId);
        }

        int guardados = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)
              FROM TratamientoInsumos
              WHERE TratamientoId = @TratamientoId
                AND InsumoId = @InsumoId
                AND CantidadUsada = @CantidadUsada;",
            new
            {
                TratamientoId = tratamiento.Id,
                InsumoId = insumo.Id,
                CantidadUsada = 4
            });

        int conIdCero = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM TratamientoInsumos WHERE TratamientoId = 0;");

        Assert.Equal(1, guardados);
        Assert.Equal(0, conIdCero);
    }

    [Fact]
    public async Task ActualizarTratamiento_ReemplazaLosInsumosExistentes()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        TratamientoRepositorySqlite repositorio = new TratamientoRepositorySqlite(unitOfWork);
        InsumoRepositorySqlite insumosRepositorio = new InsumoRepositorySqlite(unitOfWork);

        Insumo insumoUno = await CrearInsumoAsync(insumosRepositorio, "Insumo Uno");
        Insumo insumoDos = await CrearInsumoAsync(insumosRepositorio, "Insumo Dos");

        Tratamiento original = new Tratamiento(
            0,
            "Limpieza",
            5000m,
            new List<TratamientoInsumo> { new TratamientoInsumo(0, insumoUno.Id, 1) },
            TimeSpan.FromMinutes(30));

        await repositorio.AgregarTratamiento(original);

        Tratamiento modificado = new Tratamiento(
            original.Id,
            "Limpieza profunda",
            6500m,
            new List<TratamientoInsumo> { new TratamientoInsumo(original.Id, insumoDos.Id, 2) },
            TimeSpan.FromMinutes(45));

        // Act
        await repositorio.ActualizarTratamiento(modificado);

        // Assert
        Tratamiento? recuperado = await repositorio.ObtenerTratamientoPorIdAsync(original.Id);
        Assert.NotNull(recuperado);
        Assert.Equal("Limpieza profunda", recuperado!.Descripcion);
        Assert.Equal(6500m, recuperado.Costo);
        Assert.Equal(TimeSpan.FromMinutes(45), recuperado.DuracionEstimada);
        TratamientoInsumo unico = Assert.Single(recuperado.InsumosRequeridos);
        Assert.Equal(insumoDos.Id, unico.InsumoId);
        Assert.Equal(2, unico.CantidadUsada);
    }

    [Fact]
    public async Task EliminarTratamiento_EliminaTambienSusInsumos()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        TratamientoRepositorySqlite repositorio = new TratamientoRepositorySqlite(unitOfWork);
        InsumoRepositorySqlite insumosRepositorio = new InsumoRepositorySqlite(unitOfWork);

        Insumo insumo = await CrearInsumoAsync(insumosRepositorio, "Insumo Uno");

        Tratamiento tratamiento = new Tratamiento(
            0,
            "Extracción",
            4000m,
            new List<TratamientoInsumo> { new TratamientoInsumo(0, insumo.Id, 1) },
            TimeSpan.FromMinutes(60));

        await repositorio.AgregarTratamiento(tratamiento);

        // Act
        bool eliminado = await repositorio.EliminarTratamiento(tratamiento.Id);

        int insumosRestantes = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM TratamientoInsumos WHERE TratamientoId = @Id;",
            new { Id = tratamiento.Id });

        // Assert
        Assert.True(eliminado);
        Assert.Equal(0, insumosRestantes);
        Assert.Null(await repositorio.ObtenerTratamientoPorIdAsync(tratamiento.Id));
    }

    [Fact]
    public async Task AgregarTratamiento_ConTransaccionExternaActiva_NoHaceCommitAnticipado()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        TratamientoRepositorySqlite repositorio = new TratamientoRepositorySqlite(unitOfWork);

        await unitOfWork.IniciarTransaccionAsync();

        Tratamiento tratamiento = new Tratamiento(0, "Limpieza", 5000m, new List<TratamientoInsumo>());

        // Act
        await repositorio.AgregarTratamiento(tratamiento);

        await unitOfWork.RollbackAsync();

        // Assert
        Assert.True(tratamiento.Id > 0);
        Assert.Null(await repositorio.ObtenerTratamientoPorIdAsync(tratamiento.Id));
    }

    [Fact]
    public async Task BuscarTratamientos_PorIdYPorDescripcion_RetornaCoincidencias()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        TratamientoRepositorySqlite repositorio = new TratamientoRepositorySqlite(unitOfWork);

        Tratamiento primero = new Tratamiento(0, "Procedimiento Alfa", 5000m, new List<TratamientoInsumo>());
        Tratamiento segundo = new Tratamiento(0, "Procedimiento Beta", 12000m, new List<TratamientoInsumo>());

        await repositorio.AgregarTratamiento(primero);
        await repositorio.AgregarTratamiento(segundo);

        // Act
        List<Tratamiento> porId = await repositorio.BuscarTratamientos(segundo.Id.ToString());
        List<Tratamiento> porDescripcion = await repositorio.BuscarTratamientos("procedimiento alfa");

        // Assert
        Assert.Single(porId);
        Assert.Equal(segundo.Id, porId[0].Id);
        Assert.Single(porDescripcion);
        Assert.Equal(primero.Id, porDescripcion[0].Id);
    }

    [Fact]
    public async Task ObtenerPorIdConInsumosAsync_RetornaTratamientoConSuRecetaCompleta()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        TratamientoRepositorySqlite repositorio = new TratamientoRepositorySqlite(unitOfWork);
        InsumoRepositorySqlite insumosRepositorio = new InsumoRepositorySqlite(unitOfWork);

        Insumo insumoUno = await CrearInsumoAsync(insumosRepositorio, "Insumo Uno");
        Insumo insumoDos = await CrearInsumoAsync(insumosRepositorio, "Insumo Dos");

        Tratamiento tratamiento = new Tratamiento(
            0,
            "Endodoncia",
            8000.50m,
            new List<TratamientoInsumo>
            {
                new TratamientoInsumo(0, insumoUno.Id, 3),
                new TratamientoInsumo(0, insumoDos.Id, 5)
            },
            TimeSpan.FromMinutes(75));

        await repositorio.AgregarTratamiento(tratamiento);

        // Act
        Tratamiento? recuperado = await repositorio.ObtenerPorIdConInsumosAsync(tratamiento.Id);

        // Assert
        Assert.NotNull(recuperado);
        Assert.Equal("Endodoncia", recuperado!.Descripcion);
        Assert.Equal(8000.50m, recuperado.Costo);
        Assert.Equal(TimeSpan.FromMinutes(75), recuperado.DuracionEstimada);
        Assert.Equal(2, recuperado.InsumosRequeridos.Count);
        Assert.Contains(recuperado.InsumosRequeridos, i => i.InsumoId == insumoUno.Id && i.CantidadUsada == 3);
        Assert.Contains(recuperado.InsumosRequeridos, i => i.InsumoId == insumoDos.Id && i.CantidadUsada == 5);
    }

    [Fact]
    public async Task ObtenerPorIdConInsumosAsync_SinReceta_RetornaTratamientoSinInsumos()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await baseDeDatos.InicializarAsync();
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();
        TratamientoRepositorySqlite repositorio = new TratamientoRepositorySqlite(unitOfWork);

        Tratamiento tratamiento = new Tratamiento(0, "Consulta", 3000m, new List<TratamientoInsumo>());
        await repositorio.AgregarTratamiento(tratamiento);

        // Act
        Tratamiento? recuperado = await repositorio.ObtenerPorIdConInsumosAsync(tratamiento.Id);

        // Assert
        Assert.NotNull(recuperado);
        Assert.Empty(recuperado!.InsumosRequeridos);
    }
}

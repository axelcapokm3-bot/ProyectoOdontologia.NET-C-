namespace ProyectoOdontologia.Tests.Persistencia;

using CapaInfraestructura.Persistencia;
using Dapper;

public class DatabaseInitializerSemillaTests
{
    [Fact]
    public async Task InicializarAsync_BaseNuevaEjecutadaDosVeces_SiembraCatalogosSinDuplicados()
    {
        await using SqliteTestDatabase baseDeDatos = new();

        await baseDeDatos.InicializarAsync();

        long tratamientosPrimera;
        long insumosPrimera;
        long tratamientosDistintos;
        long insumosDistintos;

        await using (UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork())
        {
            tratamientosPrimera = await unitOfWork.Connection.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM Tratamientos;");
            insumosPrimera = await unitOfWork.Connection.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM Insumos;");
            tratamientosDistintos = await unitOfWork.Connection.ExecuteScalarAsync<long>(
                "SELECT COUNT(DISTINCT Descripcion COLLATE NOCASE) FROM Tratamientos;");
            insumosDistintos = await unitOfWork.Connection.ExecuteScalarAsync<long>(
                "SELECT COUNT(DISTINCT Nombre COLLATE NOCASE) FROM Insumos;");
        }

        await baseDeDatos.InicializarAsync();

        await using (UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork())
        {
            long tratamientosSegunda = await unitOfWork.Connection.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM Tratamientos;");
            long insumosSegunda = await unitOfWork.Connection.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM Insumos;");

            Assert.True(tratamientosPrimera >= 12);
            Assert.True(insumosPrimera >= 15);
            Assert.Equal(tratamientosPrimera, tratamientosDistintos);
            Assert.Equal(insumosPrimera, insumosDistintos);
            Assert.Equal(tratamientosPrimera, tratamientosSegunda);
            Assert.Equal(insumosPrimera, insumosSegunda);
        }
    }

    [Fact]
    public async Task InicializarAsync_CatalogoModificado_ConservaCambiosSinDuplicar()
    {
        await using SqliteTestDatabase baseDeDatos = new();

        await baseDeDatos.InicializarAsync();

        long tratamientosAntes;
        long insumosAntes;
        long ticksPersonalizados = TimeSpan.FromMinutes(45).Ticks;

        await using (UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork())
        {
            await unitOfWork.Connection.ExecuteAsync(
                "UPDATE Tratamientos SET Descripcion = @Descripcion, Costo = @Costo, DuracionEstimadaTicks = @Ticks WHERE Descripcion = 'Consulta general' COLLATE NOCASE;",
                new { Descripcion = "consulta general", Costo = "7777", Ticks = ticksPersonalizados });

            await unitOfWork.Connection.ExecuteAsync(
                "UPDATE Insumos SET Stock = @Stock WHERE Nombre = 'Guantes de látex' COLLATE NOCASE;",
                new { Stock = 123 });

            tratamientosAntes = await unitOfWork.Connection.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM Tratamientos;");
            insumosAntes = await unitOfWork.Connection.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM Insumos;");
        }

        await baseDeDatos.InicializarAsync();

        await using (UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork())
        {
            long tratamientosDespues = await unitOfWork.Connection.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM Tratamientos;");
            long insumosDespues = await unitOfWork.Connection.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM Insumos;");

            string? costo = await unitOfWork.Connection.ExecuteScalarAsync<string>(
                "SELECT Costo FROM Tratamientos WHERE Descripcion = 'consulta general' COLLATE NOCASE;");
            long? ticks = await unitOfWork.Connection.ExecuteScalarAsync<long?>(
                "SELECT DuracionEstimadaTicks FROM Tratamientos WHERE Descripcion = 'consulta general' COLLATE NOCASE;");
            long cantidadTratamientos = await unitOfWork.Connection.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM Tratamientos WHERE Descripcion = 'Consulta general' COLLATE NOCASE;");
            int? stock = await unitOfWork.Connection.ExecuteScalarAsync<int?>(
                "SELECT Stock FROM Insumos WHERE Nombre = 'Guantes de látex' COLLATE NOCASE;");

            Assert.Equal(tratamientosAntes, tratamientosDespues);
            Assert.Equal(insumosAntes, insumosDespues);
            Assert.Equal(1, cantidadTratamientos);
            Assert.Equal("7777", costo);
            Assert.True(ticks.HasValue);
            Assert.Equal(ticksPersonalizados, ticks!.Value);
            Assert.True(stock.HasValue);
            Assert.Equal(123, stock!.Value);
        }
    }
}

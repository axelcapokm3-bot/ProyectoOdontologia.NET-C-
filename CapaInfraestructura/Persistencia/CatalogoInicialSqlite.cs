namespace CapaInfraestructura.Persistencia;

using System;
using System.Data;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using CapaDominio.Entidades;
using Dapper;

internal static class CatalogoInicialSqlite
{
    private const string SqlInsertarTratamiento = @"
INSERT INTO Tratamientos (Descripcion, Costo, DuracionEstimadaTicks)
SELECT @Descripcion, @Costo, @DuracionEstimadaTicks
WHERE NOT EXISTS (
    SELECT 1
    FROM Tratamientos
    WHERE Descripcion = @Descripcion COLLATE NOCASE
);";

    private const string SqlInsertarInsumo = @"
INSERT INTO Insumos (Nombre, Categoria, Stock, StockReservado, StockMinimo, PuntoPedido, StockSeguridad, StockMaximo)
SELECT @Nombre, @Categoria, @Stock, 0, @StockMinimo, @PuntoPedido, @StockSeguridad, @StockMaximo
WHERE NOT EXISTS (
    SELECT 1
    FROM Insumos
    WHERE Nombre = @Nombre COLLATE NOCASE
);";

    private static readonly TratamientoSemilla[] Tratamientos =
    {
        new TratamientoSemilla("Consulta general", 5000m, 20),
        new TratamientoSemilla("Limpieza / Profilaxis", 8000m, 40),
        new TratamientoSemilla("Control ortodoncia", 6000m, 20),
        new TratamientoSemilla("Restauración con resina simple", 9000m, 40),
        new TratamientoSemilla("Restauración con resina compuesta", 12000m, 50),
        new TratamientoSemilla("Tratamiento de conducto unirradicular", 18000m, 60),
        new TratamientoSemilla("Tratamiento de conducto multirradicular", 25000m, 90),
        new TratamientoSemilla("Extracción simple", 10000m, 30),
        new TratamientoSemilla("Extracción de muela de juicio", 22000m, 60),
        new TratamientoSemilla("Blanqueamiento dental", 20000m, 60),
        new TratamientoSemilla("Sellador de fosas y fisuras", 7000m, 30),
        new TratamientoSemilla("Corona dental", 30000m, 60),
        new TratamientoSemilla("Prótesis removible", 35000m, 60),
        new TratamientoSemilla("Radiografía periapical", 3500m, 10)
    };

    private static readonly InsumoSemilla[] Insumos =
    {
        new InsumoSemilla("Guantes de látex", CategoriaInsumo.Descartable, 800, 400, 400, 200, 1200),
        new InsumoSemilla("Barbijos descartables", CategoriaInsumo.Descartable, 800, 400, 400, 200, 1200),
        new InsumoSemilla("Gasas estériles", CategoriaInsumo.Descartable, 800, 400, 400, 200, 1200),
        new InsumoSemilla("Rollos de algodón", CategoriaInsumo.Descartable, 800, 400, 400, 200, 1200),
        new InsumoSemilla("Hilo dental", CategoriaInsumo.Descartable, 800, 400, 400, 200, 1200),
        new InsumoSemilla("Cubetas de impresión", CategoriaInsumo.Descartable, 800, 400, 400, 200, 1200),
        new InsumoSemilla("Anestesia en cartucho", CategoriaInsumo.Anestesia, 300, 100, 100, 50, 300),
        new InsumoSemilla("Agujas odontológicas", CategoriaInsumo.Anestesia, 300, 100, 100, 50, 300),
        new InsumoSemilla("Resina compuesta A2", CategoriaInsumo.Restauracion, 100, 40, 40, 20, 120),
        new InsumoSemilla("Adhesivo dental", CategoriaInsumo.Restauracion, 100, 40, 40, 20, 120),
        new InsumoSemilla("Ácido grabador", CategoriaInsumo.Restauracion, 100, 40, 40, 20, 120),
        new InsumoSemilla("Cemento de ionómero", CategoriaInsumo.Restauracion, 100, 40, 40, 20, 120),
        new InsumoSemilla("Hidróxido de calcio", CategoriaInsumo.Restauracion, 100, 40, 40, 20, 120),
        new InsumoSemilla("Hipoclorito de sodio", CategoriaInsumo.Restauracion, 100, 40, 40, 20, 120),
        new InsumoSemilla("Limas endodónticas", CategoriaInsumo.Instrumental, 40, 20, 20, 10, 60)
    };

    public static async Task SembrarAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken)
    {
        foreach (TratamientoSemilla tratamiento in Tratamientos)
        {
            CommandDefinition comando = new CommandDefinition(
                SqlInsertarTratamiento,
                new
                {
                    Descripcion = tratamiento.Descripcion,
                    Costo = tratamiento.Costo.ToString(CultureInfo.InvariantCulture),
                    DuracionEstimadaTicks = TimeSpan.FromMinutes(tratamiento.DuracionMinutos).Ticks
                },
                transaction,
                cancellationToken: cancellationToken);

            await connection.ExecuteAsync(comando);
        }

        foreach (InsumoSemilla insumo in Insumos)
        {
            CommandDefinition comando = new CommandDefinition(
                SqlInsertarInsumo,
                new
                {
                    Nombre = insumo.Nombre,
                    Categoria = (int)insumo.Categoria,
                    Stock = insumo.Stock,
                    StockMinimo = insumo.StockMinimo,
                    PuntoPedido = insumo.PuntoPedido,
                    StockSeguridad = insumo.StockSeguridad,
                    StockMaximo = insumo.StockMaximo
                },
                transaction,
                cancellationToken: cancellationToken);

            await connection.ExecuteAsync(comando);
        }
    }

    private sealed class TratamientoSemilla
    {
        public TratamientoSemilla(string descripcion, decimal costo, int duracionMinutos)
        {
            Descripcion = descripcion;
            Costo = costo;
            DuracionMinutos = duracionMinutos;
        }

        public string Descripcion { get; }

        public decimal Costo { get; }

        public int DuracionMinutos { get; }
    }

    private sealed class InsumoSemilla
    {
        public InsumoSemilla(
            string nombre,
            CategoriaInsumo categoria,
            int stock,
            int stockMinimo,
            int puntoPedido,
            int stockSeguridad,
            int stockMaximo)
        {
            Nombre = nombre;
            Categoria = categoria;
            Stock = stock;
            StockMinimo = stockMinimo;
            PuntoPedido = puntoPedido;
            StockSeguridad = stockSeguridad;
            StockMaximo = stockMaximo;
        }

        public string Nombre { get; }

        public CategoriaInsumo Categoria { get; }

        public int Stock { get; }

        public int StockMinimo { get; }

        public int PuntoPedido { get; }

        public int StockSeguridad { get; }

        public int StockMaximo { get; }
    }
}

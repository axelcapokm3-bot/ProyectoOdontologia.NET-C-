namespace ProyectoOdontologia.Tests.Persistencia;

using CapaInfraestructura.Persistencia;
using Dapper;
using Microsoft.Data.Sqlite;

public class DatabaseInitializerMigracionIndicesTests
{
    private static async Task CrearEsquemaLegadoAsync(string connectionString)
    {
        await using SqliteConnection conexion = new SqliteConnection(connectionString);
        await conexion.OpenAsync();

        await using SqliteCommand comando = conexion.CreateCommand();
        comando.CommandText = @"
CREATE TABLE Usuarios (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    NombreUsuario TEXT NOT NULL,
    Email TEXT NOT NULL,
    PasswordHash TEXT NOT NULL,
    Rol INTEGER NOT NULL,
    EstaActivo INTEGER NOT NULL
);

INSERT INTO Usuarios (Id, NombreUsuario, Email, PasswordHash, Rol, EstaActivo)
VALUES (3, 'usuario3', 'usuario3@example.com', 'hash', 1, 1);

CREATE TABLE Pacientes (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UsuarioId INTEGER NULL,
    Nombre TEXT NOT NULL,
    Apellido TEXT NOT NULL,
    FechaNacimiento TEXT NOT NULL,
    Telefono TEXT NOT NULL,
    Email TEXT NOT NULL
);

INSERT INTO Pacientes (Id, UsuarioId, Nombre, Apellido, FechaNacimiento, Telefono, Email)
VALUES
    (2, 3, 'Ana', 'Gomez', '1990-01-01', '555-0002', 'ana@example.com'),
    (5, 6, 'Luis', 'Perez', '1991-02-02', '555-0005', 'luis@example.com'),
    (6, 3, 'Marta', 'Diaz', '1992-03-03', '555-0006', 'marta@example.com');

CREATE TABLE Odontologos (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UsuarioId INTEGER NULL,
    Nombre TEXT NOT NULL,
    Matricula TEXT NOT NULL,
    Especialidad TEXT NOT NULL,
    Telefono TEXT NOT NULL
);

INSERT INTO Odontologos (Id, UsuarioId, Nombre, Matricula, Especialidad, Telefono)
VALUES (1, 6, 'Carlos', 'MAT-0001', 'General', '55500011');";

        await comando.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task InicializarAsync_BaseLegadaConDuplicadosYHuerfanos_SaneaYAgregaRestricciones()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();
        await CrearEsquemaLegadoAsync(baseDeDatos.ConnectionString);

        // Act
        await baseDeDatos.InicializarAsync();

        // Assert
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();

        int? usuarioPacienteConservado = await unitOfWork.Connection.ExecuteScalarAsync<int?>(
            "SELECT UsuarioId FROM Pacientes WHERE Id = 2;");
        int? usuarioPacienteDuplicado = await unitOfWork.Connection.ExecuteScalarAsync<int?>(
            "SELECT UsuarioId FROM Pacientes WHERE Id = 6;");
        int? usuarioPacienteHuerfano = await unitOfWork.Connection.ExecuteScalarAsync<int?>(
            "SELECT UsuarioId FROM Pacientes WHERE Id = 5;");
        int? usuarioOdontologoHuerfano = await unitOfWork.Connection.ExecuteScalarAsync<int?>(
            "SELECT UsuarioId FROM Odontologos WHERE Id = 1;");

        Assert.Equal(3, usuarioPacienteConservado);
        Assert.Null(usuarioPacienteDuplicado);
        Assert.Null(usuarioPacienteHuerfano);
        Assert.Null(usuarioOdontologoHuerfano);

        List<string> clavesPacientes = (await unitOfWork.Connection.QueryAsync<string>(
            "SELECT \"table\" FROM pragma_foreign_key_list('Pacientes');")).ToList();
        List<string> clavesOdontologos = (await unitOfWork.Connection.QueryAsync<string>(
            "SELECT \"table\" FROM pragma_foreign_key_list('Odontologos');")).ToList();

        Assert.Contains("Usuarios", clavesPacientes);
        Assert.Contains("Usuarios", clavesOdontologos);

        int indices = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)
              FROM sqlite_master
              WHERE type = 'index'
                AND name IN (
                    'IX_Pacientes_UsuarioId',
                    'IX_Pacientes_Email_Unico',
                    'IX_Odontologos_UsuarioId',
                    'IX_Odontologos_Matricula_Unico'
                );");

        Assert.Equal(4, indices);
    }

    [Fact]
    public async Task InicializarAsync_BaseNuevaEjecutadaDosVeces_CreaRestriccionesSinDuplicarlas()
    {
        // Arrange
        await using SqliteTestDatabase baseDeDatos = new();

        // Act
        await baseDeDatos.InicializarAsync();
        await baseDeDatos.InicializarAsync();

        // Assert
        await using UnitOfWorkSqlite unitOfWork = baseDeDatos.CrearUnitOfWork();

        int indices = await unitOfWork.Connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)
              FROM sqlite_master
              WHERE type = 'index'
                AND name IN (
                    'IX_Pacientes_UsuarioId',
                    'IX_Pacientes_Email_Unico',
                    'IX_Odontologos_UsuarioId',
                    'IX_Odontologos_Matricula_Unico'
                );");

        List<string> clavesPacientes = (await unitOfWork.Connection.QueryAsync<string>(
            "SELECT \"table\" FROM pragma_foreign_key_list('Pacientes');")).ToList();
        List<string> clavesOdontologos = (await unitOfWork.Connection.QueryAsync<string>(
            "SELECT \"table\" FROM pragma_foreign_key_list('Odontologos');")).ToList();

        Assert.Equal(4, indices);
        Assert.Contains("Usuarios", clavesPacientes);
        Assert.Contains("Usuarios", clavesOdontologos);
    }
}

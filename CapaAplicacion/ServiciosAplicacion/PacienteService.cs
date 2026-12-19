namespace ProyectoOdontologia.CapaAplicacion.ServiciosAplicacion;

using global::CapaAplicacion.Interfaces;
using global::CapaAplicacion.Mappers;
using global::ProyectoOdontologia.CapaAplicacion.DtosInput;
using global::ProyectoOdontologia.CapaAplicacion.DtosOutput;
using global::CapaDominio.Entidades;
using CapaDominio.Excepciones;
using ProyectoOdontologia.CapaAplicacion.Excepciones;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public class PacienteService : IPacienteService
{
    private readonly IRepositorioPaciente _repositorioPaciente;
    private readonly IRepositorioUsuario? _repositorioUsuario;
    private readonly IUnitOfWork _unitOfWork;

    public PacienteService(
        IRepositorioPaciente repositorioPaciente,
        IRepositorioUsuario repositorioUsuario,
        IUnitOfWork unitOfWork)
    {
        _repositorioPaciente = repositorioPaciente;
        _repositorioUsuario = repositorioUsuario;
        _unitOfWork = unitOfWork;
    }

    public async Task RegistrarPacienteAsync(PacienteDtoInput paciente)
    {
        if (!ValidadorNombre(paciente))
        {
            throw new ArgumentException("El nombre del paciente contiene caracteres no válidos o está vacío.");
        }

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            Paciente nuevoPaciente = new Paciente(
                0,
                paciente.Nombre,
                paciente.Apellido,
                paciente.FechaNacimiento,
                paciente.Telefono,
                paciente.Email,
                paciente.UsuarioId);

            if (!await ValidadorDeEmail(nuevoPaciente))
            {
                throw new InvalidOperationException($"El correo electrónico '{paciente.Email}' ya está registrado.");
            }

            if (!await ValidarTelefono(nuevoPaciente))
            {
                throw new InvalidOperationException($"El teléfono '{paciente.Telefono}' ya está registrado por otro paciente.");
            }

            await _repositorioPaciente.AgregarPaciente(nuevoPaciente);

            if (transaccionPropia)
                await _unitOfWork.CommitAsync();
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync();

            throw;
        }
    }

    public bool ValidadorNombre(PacienteDtoInput paciente)
    {
        if (string.IsNullOrWhiteSpace(paciente.Nombre))
        {
            return false;
        }

        foreach (char caracter in paciente.Nombre)
        {
            if (!char.IsLetter(caracter) && !char.IsWhiteSpace(caracter))
            {
                return false;
            }
        }

        return true;
    }

    public async Task<bool> ValidadorDeEmail(Paciente paciente)
    {
        IEnumerable<Paciente> pacientes = await _repositorioPaciente.ObtenerTodos();

        foreach (Paciente existente in pacientes)
        {
            if (paciente.Id != existente.Id)
            {
                if (paciente.Email.Equals(existente.Email, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
        }

        return true;
    }

    public async Task<bool> ValidarTelefono(Paciente paciente)
    {
        IEnumerable<Paciente> pacientes = await _repositorioPaciente.ObtenerTodos();

        foreach (Paciente existente in pacientes)
        {
            if (paciente.Id != existente.Id)
            {
                if (existente.Telefono.Equals(paciente.Telefono))
                {
                    return false;
                }
            }
        }

        return true;
    }

    public async Task<IEnumerable<PacienteDtoOutput>> ObtenerTodosLosPacientesAsync()
    {
        IEnumerable<Paciente> pacientes = await _repositorioPaciente.ObtenerTodos();
        List<Paciente> listaPacientes = new List<Paciente>();

        foreach (Paciente paciente in pacientes)
        {
            listaPacientes.Add(paciente);
        }

        return PacienteMapper.MapMany(listaPacientes);
    }

    public async Task<List<PacienteDtoOutput>> BuscarPacientesAsync(string criterio)
    {
        List<Paciente> pacientes = await _repositorioPaciente.BuscarPacientes(criterio);
        return PacienteMapper.MapMany(pacientes);
    }

    public async Task<PacienteDtoOutput> ObtenerPacientePorIdAsync(int id)
    {
        Paciente? paciente = await _repositorioPaciente.ObtenerPacientePorId(id);

        if (paciente == null)
        {
            throw new RecursoNoEncontradoException(id);
        }

        return PacienteMapper.Map(paciente);
    }

    public async Task ActualizarPacienteAsync(int id, PacienteDtoInput pacienteEditado)
    {
        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            Paciente pacienteModificado = new Paciente(
                id,
                pacienteEditado.Nombre,
                pacienteEditado.Apellido,
                pacienteEditado.FechaNacimiento,
                pacienteEditado.Telefono,
                pacienteEditado.Email,
                pacienteEditado.UsuarioId);

            if (!await ValidadorDeEmail(pacienteModificado))
            {
                throw new InvalidOperationException($"El correo electrónico '{pacienteEditado.Email}' ya está registrado.");
            }

            if (!await ValidarTelefono(pacienteModificado))
            {
                throw new InvalidOperationException($"El teléfono '{pacienteEditado.Telefono}' ya está registrado por otro paciente.");
            }

            Paciente? existente = await _repositorioPaciente.ObtenerPacientePorId(id);

            if (existente == null)
            {
                throw new RecursoNoEncontradoException(id);
            }

            await _repositorioPaciente.ActualizarPaciente(pacienteModificado);

            if (transaccionPropia)
                await _unitOfWork.CommitAsync();
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync();

            throw;
        }
    }

    public async Task<bool> EliminarPacienteAsync(int id)
    {
        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            Paciente? existente = await _repositorioPaciente.ObtenerPacientePorId(id);

            if (existente == null)
            {
                throw new RecursoNoEncontradoException(id);
            }

            bool eliminado = await _repositorioPaciente.EliminarPaciente(id);

            if (!eliminado)
            {
                throw new RecursoNoEncontradoException(id);
            }

            if (transaccionPropia)
                await _unitOfWork.CommitAsync();

            return true;
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync();

            throw;
        }
    }

    public async Task VincularUsuarioAsync(int pacienteId, int usuarioId)
    {
        if (pacienteId <= 0)
        {
            throw new ArgumentException("El ID del paciente debe ser un número positivo.", nameof(pacienteId));
        }

        if (usuarioId <= 0)
        {
            throw new ArgumentException("El ID del usuario debe ser un número positivo.", nameof(usuarioId));
        }

        if (_repositorioUsuario is null)
        {
            throw new InvalidOperationException("El repositorio de usuarios no está configurado.");
        }

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            Paciente? paciente = await _repositorioPaciente.ObtenerPacientePorId(pacienteId);

            if (paciente is null)
            {
                throw new RecursoNoEncontradoException(pacienteId);
            }

            Usuario? usuario = await _repositorioUsuario.ObtenerPorIdAsync(usuarioId);

            if (usuario is null)
            {
                throw new AplicacionException($"No se encontró el usuario con ID {usuarioId}.");
            }

            if (usuario.Rol != RolUsuario.Paciente)
            {
                throw new AplicacionException("El usuario debe tener el rol Paciente para vincularse a un paciente.");
            }

            Paciente? pacienteDelUsuario = await _repositorioPaciente.ObtenerPacientePorUsuarioIdAsync(usuarioId);

            if (pacienteDelUsuario is not null && pacienteDelUsuario.Id != pacienteId)
            {
                throw new AplicacionException("El usuario ya está vinculado a otro paciente.");
            }

            try
            {
                paciente.VincularUsuario(usuarioId);
            }
            catch (DomainException ex)
            {
                throw TraductorExcepcionesDominio.Traducir(ex);
            }

            await _repositorioPaciente.VincularUsuarioAsync(pacienteId, usuarioId);

            if (transaccionPropia)
                await _unitOfWork.CommitAsync();
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync();

            throw;
        }
    }

}

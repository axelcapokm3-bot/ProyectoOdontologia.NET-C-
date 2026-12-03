namespace ProyectoOdontologia.CapaAplicacion.ServiciosAplicacion;

using global::CapaAplicacion.Interfaces;
using global::CapaAplicacion.Mappers;
using global::ProyectoOdontologia.CapaAplicacion.DtosInput;
using global::ProyectoOdontologia.CapaAplicacion.DtosOutput;
using global::CapaDominio.Entidades;
using global::CapaDominio.Excepciones;
using global::CapaDominio.ObjetosDeValor;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public class TurnosService : ITurnosService
{
    private readonly IRepositorioTurnos _repositorioTurnos;
    private readonly IRepositorioTratamiento _repositorioTratamiento;
    private readonly IRepositorioPaciente _repositorioPaciente;
    private readonly IRepositorioOdontologo? _repositorioOdontologo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITratamientoService? _tratamientoService;

    public TurnosService(
        IRepositorioTurnos repositorioTurnos,
        IRepositorioTratamiento repositorioTratamiento,
        IRepositorioPaciente repositorioPaciente,
        IUnitOfWork unitOfWork,
        ITratamientoService? tratamientoService = null,
        IRepositorioOdontologo? repositorioOdontologo = null)
    {
        _repositorioTurnos = repositorioTurnos;
        _repositorioTratamiento = repositorioTratamiento;
        _repositorioPaciente = repositorioPaciente;
        _repositorioOdontologo = repositorioOdontologo;
        _unitOfWork = unitOfWork;
        _tratamientoService = tratamientoService;
    }

    public async Task<int> RegistrarTurnoAsync(CrearTurnoRequestDto nuevoTurno, CancellationToken cancellationToken = default)
    {
        if (nuevoTurno == null)
            throw new ArgumentNullException(nameof(nuevoTurno));

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            Tratamiento? tratamiento = await _repositorioTratamiento.ObtenerTratamientoPorIdAsync(
                nuevoTurno.TratamientoId,
                cancellationToken);

            if (tratamiento == null)
                throw new TratamientoNoEncontradoException(nuevoTurno.TratamientoId);

            Paciente? paciente = await _repositorioPaciente.ObtenerPacientePorId(nuevoTurno.PacienteId);

            if (paciente == null)
                throw new PacienteNoEncontradoException(nuevoTurno.PacienteId);

            if (_repositorioOdontologo == null)
                throw new InvalidOperationException("No se configuró el repositorio de odontólogos.");

            Odontologo? odontologo = await _repositorioOdontologo.ObtenerOdontologoPorId(nuevoTurno.OdontologoId);

            if (odontologo == null)
                throw new OdontologoNoEncontradoException(nuevoTurno.OdontologoId);

            DateTime inicio = nuevoTurno.FechaHoraInicio;
            DateTime fin = inicio.Add(tratamiento.DuracionEstimada);

            IReadOnlyList<Turno> turnosDelDia = await _repositorioTurnos.ObtenerTurnosDelDiaAsync(
                nuevoTurno.OdontologoId,
                inicio.Date,
                cancellationToken);

            Turno turno = new Turno(
                0,
                inicio,
                fin,
                nuevoTurno.PacienteId,
                nuevoTurno.OdontologoId,
                nuevoTurno.TratamientoId);

            AgendaDiaria.ValidarDisponibilidad(turnosDelDia, turno);

            await _repositorioTurnos.AgregarTurnoAsync(turno, cancellationToken);

            if (transaccionPropia)
                await _unitOfWork.CommitAsync(cancellationToken);

            return turno.Id;
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync(cancellationToken);

            throw;
        }
    }

    public async Task<int> RegistrarTurnoParaPacienteAsync(CrearTurnoRequestDto nuevoTurno, int usuarioId, CancellationToken cancellationToken = default)
    {
        if (nuevoTurno == null)
            throw new ArgumentNullException(nameof(nuevoTurno));

        Paciente? paciente = await _repositorioPaciente.ObtenerPacientePorUsuarioIdAsync(usuarioId);

        if (paciente == null)
            throw new KeyNotFoundException("No se encontró el paciente vinculado al usuario autenticado.");

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            Tratamiento? tratamiento = await _repositorioTratamiento.ObtenerTratamientoPorIdAsync(
                nuevoTurno.TratamientoId,
                cancellationToken);

            if (tratamiento == null)
                throw new TratamientoNoEncontradoException(nuevoTurno.TratamientoId);

            if (_repositorioOdontologo == null)
                throw new InvalidOperationException("No se configuró el repositorio de odontólogos.");

            Odontologo? odontologo = await _repositorioOdontologo.ObtenerOdontologoPorId(nuevoTurno.OdontologoId);

            if (odontologo == null)
                throw new OdontologoNoEncontradoException(nuevoTurno.OdontologoId);

            DateTime inicio = nuevoTurno.FechaHoraInicio;
            DateTime fin = inicio.Add(tratamiento.DuracionEstimada);

            IReadOnlyList<Turno> turnosDelDia = await _repositorioTurnos.ObtenerTurnosDelDiaAsync(
                nuevoTurno.OdontologoId,
                inicio.Date,
                cancellationToken);

            Turno turno = new Turno(
                0,
                inicio,
                fin,
                paciente.Id,
                nuevoTurno.OdontologoId,
                nuevoTurno.TratamientoId);

            AgendaDiaria.ValidarDisponibilidad(turnosDelDia, turno);

            await _repositorioTurnos.AgregarTurnoAsync(turno, cancellationToken);

            if (transaccionPropia)
                await _unitOfWork.CommitAsync(cancellationToken);

            return turno.Id;
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync(cancellationToken);

            throw;
        }
    }

    public async Task<List<IntervaloTiempoDto>> ConsultarHuecosDisponiblesAsync(
        ConsultarHuecosRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.DuracionMinutos <= 0)
            throw new ArgumentOutOfRangeException(nameof(request), "La duración mínima debe ser mayor a 0 minutos.");

        IReadOnlyList<Turno> turnosDelDia = await _repositorioTurnos.ObtenerTurnosDelDiaAsync(
            request.OdontologoId,
            request.Fecha.Date,
            cancellationToken);

        AgendaDiaria agenda = new AgendaDiaria(request.OdontologoId, request.Fecha.Date, turnosDelDia);

        IEnumerable<IntervaloDeTiempo> huecos = agenda.ObtenerHuecosDisponibles(
            TimeSpan.FromHours(8),
            TimeSpan.FromHours(18),
            TimeSpan.FromMinutes(request.DuracionMinutos));

        List<IntervaloTiempoDto> resultado = new List<IntervaloTiempoDto>();

        foreach (IntervaloDeTiempo hueco in huecos)
        {
            resultado.Add(new IntervaloTiempoDto(hueco.Inicio, hueco.Fin));
        }

        return resultado;
    }

    public async Task CancelarTurnoAsync(int id, CancellationToken cancellationToken = default)
    {
        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            Turno? turno = await _repositorioTurnos.ObtenerTurnoPorIdAsync(id, cancellationToken);

            if (turno == null)
                throw new TurnoNoEncontradoException(id);

            turno.Cancelar();

            await _repositorioTurnos.ActualizarTurnoAsync(turno, cancellationToken);

            if (transaccionPropia)
                await _unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync(cancellationToken);

            throw;
        }
    }

    public async Task CancelarTurnoDelPacienteAsync(int id, int usuarioId, CancellationToken cancellationToken = default)
    {
        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            Paciente? paciente = await _repositorioPaciente.ObtenerPacientePorUsuarioIdAsync(usuarioId);

            if (paciente == null)
                throw new KeyNotFoundException("No se encontró el paciente vinculado al usuario autenticado.");

            Turno? turno = await _repositorioTurnos.ObtenerTurnoPorIdAsync(id, cancellationToken);

            if (turno == null)
                throw new TurnoNoEncontradoException(id);

            if (turno.PacienteId != paciente.Id)
                throw new UnauthorizedAccessException("No puede cancelar un turno que no le pertenece.");

            turno.Cancelar();

            await _repositorioTurnos.ActualizarTurnoAsync(turno, cancellationToken);

            if (transaccionPropia)
                await _unitOfWork.CommitAsync(cancellationToken);
        }
        catch
        {
            if (transaccionPropia)
                await _unitOfWork.RollbackAsync(cancellationToken);

            throw;
        }
    }

    public async Task CompletarTurnoAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new TurnoNoEncontradoException(id);

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        Turno? turno = await _repositorioTurnos.ObtenerTurnoPorIdAsync(id, cancellationToken);

        if (turno == null)
            throw new TurnoNoEncontradoException(id);

        if (turno.Estado == EstadoTurno.Completado)
        {
            if (transaccionPropia)
                await _unitOfWork.CommitAsync(cancellationToken);

            return;
        }

        turno.Completar();

        if (_tratamientoService == null)
            throw new InvalidOperationException("No se configuró el servicio de tratamientos para consumir insumos.");

        await _tratamientoService.ConsumirInsumosAsync(turno.TratamientoId, cancellationToken);
        await _repositorioTurnos.ActualizarTurnoAsync(turno, cancellationToken);

        if (transaccionPropia)
            await _unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task RegistrarTurnoAsync(TurnoDtoInput turnoDto)
    {
        if (turnoDto == null)
            throw new ArgumentNullException(nameof(turnoDto));

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        if (transaccionPropia)
            await _unitOfWork.BeginTransactionAsync();

        try
        {
            Tratamiento? tratamiento = await _repositorioTratamiento.ObtenerTratamientoPorId(turnoDto.TratamientoId);

            if (tratamiento == null)
                throw new TratamientoNoEncontradoException(turnoDto.TratamientoId);

            Paciente? paciente = await _repositorioPaciente.ObtenerPacientePorId(turnoDto.PacienteId);

            if (paciente == null)
                throw new PacienteNoEncontradoException(turnoDto.PacienteId);

            if (_repositorioOdontologo == null)
                throw new InvalidOperationException("No se configuró el repositorio de odontólogos.");

            Odontologo? odontologo = await _repositorioOdontologo.ObtenerOdontologoPorId(turnoDto.OdontologoId);

            if (odontologo == null)
                throw new OdontologoNoEncontradoException(turnoDto.OdontologoId);

            IEnumerable<Turno> turnosOdontologo = await _repositorioTurnos.ObtenerTodos();

            Turno nuevoTurno = new Turno(
                0,
                turnoDto.FechaHoraInicio,
                turnoDto.FechaHoraFin,
                turnoDto.PacienteId,
                turnoDto.OdontologoId,
                turnoDto.TratamientoId);

            AgendaDiaria agendaDelDia = new AgendaDiaria(
                nuevoTurno.OdontologoId,
                nuevoTurno.FechaHoraInicio.Date,
                new List<Turno>());

            foreach (Turno turnoExistente in turnosOdontologo)
            {
                if (turnoExistente.OdontologoId == nuevoTurno.OdontologoId &&
                    turnoExistente.FechaHoraInicio.Date == nuevoTurno.FechaHoraInicio.Date &&
                    turnoExistente.Estado != EstadoTurno.Cancelado)
                {
                    agendaDelDia.AgregarTurno(turnoExistente);
                }
            }

            agendaDelDia.ValidarDisponibilidad(nuevoTurno);

            await _repositorioTurnos.AgregarTurno(nuevoTurno);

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

    public async Task<TurnoDtoOutput> ObtenerTurnoPorIdAsync(int id)
    {
        Turno? turno = await _repositorioTurnos.ObtenerTurnoPorId(id);

        if (turno == null)
            throw new TurnoNoEncontradoException(id);

        return TurnoMapper.Map(turno);
    }

    public async Task<List<TurnoDtoOutput>> BuscarTurnosAsync(string criterio)
    {
        List<Turno> turnos = await _repositorioTurnos.BuscarTurnos(criterio);
        return TurnoMapper.MapMany(turnos);
    }

    public async Task ActualizarTurnoAsync(int id, TurnoDtoInput turnoEditado)
    {
        if (turnoEditado == null)
            throw new ArgumentNullException(nameof(turnoEditado));

        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        await _unitOfWork.BeginTransactionAsync();

        try
        {
            Turno? existente = await _repositorioTurnos.ObtenerTurnoPorId(id);

            if (existente == null)
                throw new TurnoNoEncontradoException(id);

            Tratamiento? tratamiento = await _repositorioTratamiento.ObtenerTratamientoPorId(turnoEditado.TratamientoId);

            if (tratamiento == null)
                throw new TratamientoNoEncontradoException(turnoEditado.TratamientoId);

            Paciente? paciente = await _repositorioPaciente.ObtenerPacientePorId(turnoEditado.PacienteId);

            if (paciente == null)
                throw new PacienteNoEncontradoException(turnoEditado.PacienteId);

            if (_repositorioOdontologo == null)
                throw new InvalidOperationException("No se configuró el repositorio de odontólogos.");

            Odontologo? odontologo = await _repositorioOdontologo.ObtenerOdontologoPorId(turnoEditado.OdontologoId);

            if (odontologo == null)
                throw new OdontologoNoEncontradoException(turnoEditado.OdontologoId);

            DateTime inicio = turnoEditado.FechaHoraInicio;
            DateTime fin = inicio.Add(tratamiento.DuracionEstimada);

            existente.Reprogramar(inicio, fin);

            IReadOnlyList<Turno> turnosDelDia = await _repositorioTurnos.ObtenerTurnosDelDiaAsync(
                turnoEditado.OdontologoId,
                inicio.Date);

            IntervaloDeTiempo nuevoHorario = new IntervaloDeTiempo(inicio, fin);

            for (int indice = 0; indice < turnosDelDia.Count; indice++)
            {
                Turno turnoActual = turnosDelDia[indice];

                if (turnoActual.Id == existente.Id)
                    continue;

                if (turnoActual.Estado == EstadoTurno.Cancelado)
                    continue;

                if (turnoActual.Horario.SeSolapaCon(nuevoHorario))
                    throw new TurnoSolapadoException("El turno se solapa con otro turno existente de la agenda.");
            }

            Turno turnoModificado = new Turno(
                id,
                inicio,
                fin,
                turnoEditado.PacienteId,
                turnoEditado.OdontologoId,
                turnoEditado.TratamientoId,
                existente.Estado);

            await _repositorioTurnos.ActualizarTurno(turnoModificado);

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

    public async Task<bool> EliminarTurnoAsync(int id)
    {
        bool transaccionPropia = !_unitOfWork.TransaccionActiva;

        await _unitOfWork.BeginTransactionAsync();

        try
        {
            Turno? existe = await _repositorioTurnos.ObtenerTurnoPorId(id);

            if (existe == null)
                throw new TurnoNoEncontradoException(id);

            bool eliminado = await _repositorioTurnos.EliminarTurno(id);

            if (!eliminado)
                throw new TurnoNoEncontradoException(id);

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

    public async Task<IEnumerable<TurnoDtoOutput>> ObtenerTodosLosTurnosAsync()
    {
        IEnumerable<Turno> turnos = await _repositorioTurnos.ObtenerTodos();
        List<Turno> listaTurnos = new List<Turno>();

        foreach (Turno turno in turnos)
        {
            listaTurnos.Add(turno);
        }

        return TurnoMapper.MapMany(listaTurnos);
    }

    public async Task<IEnumerable<TurnoDtoOutput>> ObtenerTurnosDelPacienteAsync(int usuarioId)
    {
        Paciente? paciente = await _repositorioPaciente.ObtenerPacientePorUsuarioIdAsync(usuarioId);

        if (paciente == null)
            throw new KeyNotFoundException("No se encontró el paciente vinculado al usuario autenticado.");

        IEnumerable<Turno> turnos = await _repositorioTurnos.ObtenerTodos();
        List<Turno> turnosPaciente = new List<Turno>();

        foreach (Turno turno in turnos)
        {
            if (turno.PacienteId == paciente.Id)
            {
                turnosPaciente.Add(turno);
            }
        }

        return TurnoMapper.MapMany(turnosPaciente);
    }

    public async Task<List<IntervaloDeTiempo>> ObtenerHuecosDisponiblesAsync(
        int odontologoId,
        DateTime fecha,
        TimeSpan duracionRequerida)
    {
        IEnumerable<Turno> todos = await _repositorioTurnos.ObtenerTodos();
        List<Turno> turnosDelDia = new List<Turno>();

        foreach (Turno turno in todos)
        {
            if (turno.OdontologoId == odontologoId &&
                turno.Estado != EstadoTurno.Cancelado &&
                turno.Horario.Inicio.Date == fecha.Date)
            {
                turnosDelDia.Add(turno);
            }
        }

        turnosDelDia.Sort(CompararTurnosPorInicio);

        List<IntervaloDeTiempo> huecosEncontrados = new List<IntervaloDeTiempo>();

        DateTime inicioJornada = fecha.Date.AddHours(8);
        DateTime finJornada = fecha.Date.AddHours(18);
        DateTime puntero = inicioJornada;

        foreach (Turno turno in turnosDelDia)
        {
            if (puntero < turno.Horario.Inicio)
            {
                IntervaloDeTiempo hueco = new IntervaloDeTiempo(puntero, turno.Horario.Inicio);

                if (hueco.Duracion >= duracionRequerida)
                {
                    huecosEncontrados.Add(hueco);
                }
            }

            if (turno.Horario.Fin > puntero)
            {
                puntero = turno.Horario.Fin;
            }
        }

        if (puntero < finJornada)
        {
            IntervaloDeTiempo huecoFinal = new IntervaloDeTiempo(puntero, finJornada);

            if (huecoFinal.Duracion >= duracionRequerida)
            {
                huecosEncontrados.Add(huecoFinal);
            }
        }

        return huecosEncontrados;
    }

    public IntervaloDeTiempo? SeleccionarMejorHuecoBestFit(
        List<IntervaloDeTiempo> huecos,
        TimeSpan duracionRequerida)
    {
        IntervaloDeTiempo? mejorHueco = null;
        TimeSpan menorResiduo = TimeSpan.MaxValue;

        for (int i = 0; i < huecos.Count; i++)
        {
            TimeSpan residuo = huecos[i].Duracion - duracionRequerida;

            if (residuo < TimeSpan.Zero)
                continue;

            if (residuo == TimeSpan.Zero)
            {
                return new IntervaloDeTiempo(
                    huecos[i].Inicio,
                    huecos[i].Inicio.Add(duracionRequerida));
            }

            if (residuo < menorResiduo)
            {
                menorResiduo = residuo;
                mejorHueco = huecos[i];
            }
        }

        if (mejorHueco != null)
        {
            return new IntervaloDeTiempo(
                mejorHueco.Inicio,
                mejorHueco.Inicio.Add(duracionRequerida));
        }

        return null;
    }

    private static int CompararTurnosPorInicio(Turno primero, Turno segundo)
    {
        return primero.Horario.Inicio.CompareTo(segundo.Horario.Inicio);
    }
}

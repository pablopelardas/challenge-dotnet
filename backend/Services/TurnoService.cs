using Microsoft.EntityFrameworkCore;
using TurnosMedicos.Data;
using TurnosMedicos.Models;

namespace TurnosMedicos.Services;

public class TurnoService
{
    private readonly AppDbContext _context;
    private readonly NoShowPolicyService _policy;
    private readonly TimeProvider _time;

    public TurnoService(AppDbContext context, NoShowPolicyService policy, TimeProvider time)
    {
        _context = context;
        _policy = policy;
        _time = time;
    }

    public Task<List<Turno>> ObtenerTodosAsync()
    {
        return _context.Turnos
            .Include(t => t.Paciente)
            .Include(t => t.Medico)
            .ToListAsync();
    }

    public Task<Turno?> ObtenerPorIdAsync(int id)
    {
        return _context.Turnos
            .Include(t => t.Paciente)
            .Include(t => t.Medico)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<TurnoServiceResult<Turno>> ActualizarEstadoAsync(int id, EstadoTurno nuevoEstado)
    {
        if (nuevoEstado == EstadoTurno.NoShow || nuevoEstado == EstadoTurno.Cancelado)
            return TurnoServiceResult<Turno>.Fail(
                "Para registrar una ausencia use POST /turnos/{id}/ausencia. Para cancelar use POST /turnos/{id}/cancelar.",
                400);

        var turno = await _context.Turnos.FindAsync(id);
        if (turno is null)
            return TurnoServiceResult<Turno>.Fail("Turno no encontrado.", 404);

        turno.Estado = nuevoEstado;
        await _context.SaveChangesAsync();
        return TurnoServiceResult<Turno>.Ok(turno);
    }

    public async Task<TurnoServiceResult<Turno>> CrearAsync(Turno turno)
    {
        var now = Now();

        if (turno.PacienteId is null)
            return TurnoServiceResult<Turno>.Fail("Paciente es obligatorio.", 400);

        var paciente = await _context.Pacientes.FindAsync(turno.PacienteId);
        if (paciente is null)
            return TurnoServiceResult<Turno>.Fail("Paciente no encontrado.", 404);

        var bloqueo = _policy.EvaluarBloqueo(paciente);
        if (bloqueo.EstaBloqueado)
        {
            if (bloqueo.PlazoVencido)
            {
                paciente.Bloqueado = false;
                paciente.FechaBloqueo = null;
                paciente.NoShowCount = 0;
            }
            else
            {
                var msg = bloqueo.FechaFinBloqueo is null
                    ? "El paciente esta bloqueado para agendar turnos online."
                    : $"El paciente esta bloqueado para agendar turnos online hasta el {bloqueo.FechaFinBloqueo:dd/MM/yyyy HH:mm}.";
                return TurnoServiceResult<Turno>.Fail(msg, 400);
            }
        }

        if (!await _context.Medicos.AnyAsync(m => m.Id == turno.MedicoId))
            return TurnoServiceResult<Turno>.Fail("Medico no encontrado.", 404);

        if (turno.FechaHora <= now)
            return TurnoServiceResult<Turno>.Fail("La fecha del turno debe ser futura.", 400);

        var conflicto = await _context.Turnos.AnyAsync(t =>
            t.MedicoId == turno.MedicoId &&
            t.FechaHora == turno.FechaHora &&
            t.Estado != EstadoTurno.Cancelado);
        if (conflicto)
            return TurnoServiceResult<Turno>.Fail("El medico ya tiene un turno en ese horario.", 400);

        turno.FechaCreacion = now;
        turno.Estado = EstadoTurno.Pendiente;
        _context.Turnos.Add(turno);
        await _context.SaveChangesAsync();
        return TurnoServiceResult<Turno>.Ok(turno);
    }

    public async Task<TurnoServiceResult<Turno>> CancelarAsync(int id)
    {
        var turno = await _context.Turnos
            .Include(t => t.Paciente)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (turno is null)
            return TurnoServiceResult<Turno>.Fail("Turno no encontrado.", 404);

        var resultado = _policy.EvaluarCancelacion(turno);
        if (resultado == CancelacionResultado.NoOp)
            return TurnoServiceResult<Turno>.Ok(turno);

        turno.Estado = EstadoTurno.Cancelado;
        if (resultado == CancelacionResultado.Tardia && turno.Paciente is not null)
            AplicarPenalizacion(turno.Paciente, Now());

        await _context.SaveChangesAsync();
        return TurnoServiceResult<Turno>.Ok(turno);
    }

    public async Task<TurnoServiceResult<Turno>> MarcarAusenciaAsync(int id)
    {
        var turno = await _context.Turnos
            .Include(t => t.Paciente)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (turno is null)
            return TurnoServiceResult<Turno>.Fail("Turno no encontrado.", 404);

        var resultado = _policy.EvaluarAusencia(turno);
        switch (resultado)
        {
            case AusenciaResultado.NoOp:
                return TurnoServiceResult<Turno>.Ok(turno);
            case AusenciaResultado.TurnoFuturo:
                return TurnoServiceResult<Turno>.Fail("El turno todavia no ocurrio.", 400);
        }

        turno.Estado = EstadoTurno.NoShow;
        if (turno.Paciente is not null)
            AplicarPenalizacion(turno.Paciente, Now());

        await _context.SaveChangesAsync();
        return TurnoServiceResult<Turno>.Ok(turno);
    }

    private DateTime Now() => _time.GetUtcNow().UtcDateTime;

    private static void AplicarPenalizacion(Paciente paciente, DateTime now)
    {
        paciente.NoShowCount++;
        if (paciente.NoShowCount >= NoShowPolicyService.LimiteAusencias)
        {
            paciente.Bloqueado = true;
            paciente.FechaBloqueo = now;
        }
    }
}

public record TurnoServiceResult<T>(bool Success, T? Value, string? Error, int StatusCode)
{
    public static TurnoServiceResult<T> Ok(T value) => new(true, value, null, 200);
    public static TurnoServiceResult<T> Fail(string error, int statusCode) => new(false, default, error, statusCode);
}

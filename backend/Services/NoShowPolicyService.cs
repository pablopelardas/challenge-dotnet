using TurnosMedicos.Models;

namespace TurnosMedicos.Services;

public class NoShowPolicyService
{
    public const int LimiteAusencias = 3;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromDays(30);

    private readonly TimeProvider _time;

    public NoShowPolicyService(TimeProvider time)
    {
        _time = time;
    }

    public BloqueoEvaluacion EvaluarBloqueo(Paciente paciente)
    {
        if (!paciente.Bloqueado)
            return new BloqueoEvaluacion(false, false, null);

        var fechaFin = paciente.FechaBloqueo?.Add(DuracionBloqueo);
        var vencido = fechaFin is not null && fechaFin.Value <= Now();
        return new BloqueoEvaluacion(true, vencido, fechaFin);
    }

    public CancelacionResultado EvaluarCancelacion(Turno turno)
    {
        if (!EsEstadoActivo(turno.Estado))
            return CancelacionResultado.NoOp;

        var horas = (turno.FechaHora - Now()).TotalHours;
        return horas >= 0 && horas < 24
            ? CancelacionResultado.Tardia
            : CancelacionResultado.ConTiempo;
    }

    public AusenciaResultado EvaluarAusencia(Turno turno)
    {
        if (!EsEstadoActivo(turno.Estado))
            return AusenciaResultado.NoOp;

        return turno.FechaHora >= Now()
            ? AusenciaResultado.TurnoFuturo
            : AusenciaResultado.Penalizable;
    }

    private DateTime Now() => _time.GetUtcNow().UtcDateTime;

    private static bool EsEstadoActivo(EstadoTurno estado) =>
        estado == EstadoTurno.Pendiente || estado == EstadoTurno.Confirmado;
}

public record BloqueoEvaluacion(bool EstaBloqueado, bool PlazoVencido, DateTime? FechaFinBloqueo);

public enum CancelacionResultado { NoOp, ConTiempo, Tardia }

public enum AusenciaResultado { NoOp, TurnoFuturo, Penalizable }

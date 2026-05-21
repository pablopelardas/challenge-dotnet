using TurnosMedicos.Models;

namespace TurnosMedicos.Services;

public class NoShowPolicyService
{
    public const int LimiteAusencias = 3;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromDays(30);

    public BloqueoEvaluacion EvaluarBloqueo(Paciente paciente, DateTime now)
    {
        if (!paciente.Bloqueado)
            return new BloqueoEvaluacion(false, false, null);

        var fechaFin = paciente.FechaBloqueo?.Add(DuracionBloqueo);
        var vencido = fechaFin is not null && fechaFin.Value <= now;
        return new BloqueoEvaluacion(true, vencido, fechaFin);
    }

    public CancelacionResultado EvaluarCancelacion(Turno turno, DateTime now)
    {
        if (!EsEstadoActivo(turno.Estado))
            return CancelacionResultado.NoOp;

        var horas = (turno.FechaHora - now).TotalHours;
        return horas >= 0 && horas < 24
            ? CancelacionResultado.Tardia
            : CancelacionResultado.ConTiempo;
    }

    public AusenciaResultado EvaluarAusencia(Turno turno, DateTime now)
    {
        if (!EsEstadoActivo(turno.Estado))
            return AusenciaResultado.NoOp;

        return turno.FechaHora >= now
            ? AusenciaResultado.TurnoFuturo
            : AusenciaResultado.Penalizable;
    }

    public bool DispararaBloqueo(int noShowCountActual) =>
        noShowCountActual + 1 >= LimiteAusencias;

    private static bool EsEstadoActivo(EstadoTurno estado) =>
        estado == EstadoTurno.Pendiente || estado == EstadoTurno.Confirmado;
}

public record BloqueoEvaluacion(bool EstaBloqueado, bool PlazoVencido, DateTime? FechaFinBloqueo);

public enum CancelacionResultado { NoOp, ConTiempo, Tardia }

public enum AusenciaResultado { NoOp, TurnoFuturo, Penalizable }

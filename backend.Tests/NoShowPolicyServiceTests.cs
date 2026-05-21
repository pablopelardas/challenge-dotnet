using Microsoft.Extensions.Time.Testing;
using TurnosMedicos.Models;
using TurnosMedicos.Services;
using Xunit;

namespace TurnosMedicos.Tests;

public class NoShowPolicyServiceTests
{
    private static readonly DateTime AhoraFijo = new(2026, 5, 21, 12, 0, 0, DateTimeKind.Utc);

    private static NoShowPolicyService BuildService(DateTime? now = null) =>
        new(new FakeTimeProvider(now ?? AhoraFijo));

    [Fact]
    public void EvaluarBloqueo_paciente_no_bloqueado_devuelve_no_bloqueado()
    {
        var policy = BuildService();
        var paciente = new Paciente { Bloqueado = false };

        var result = policy.EvaluarBloqueo(paciente);

        Assert.False(result.EstaBloqueado);
        Assert.False(result.PlazoVencido);
    }

    [Fact]
    public void EvaluarBloqueo_bloqueado_dentro_del_plazo_no_vence()
    {
        var policy = BuildService();
        var paciente = new Paciente { Bloqueado = true, FechaBloqueo = AhoraFijo.AddDays(-10) };

        var result = policy.EvaluarBloqueo(paciente);

        Assert.True(result.EstaBloqueado);
        Assert.False(result.PlazoVencido);
        Assert.Equal(AhoraFijo.AddDays(20), result.FechaFinBloqueo);
    }

    [Fact]
    public void EvaluarBloqueo_bloqueado_plazo_vencido_marca_vencido()
    {
        var policy = BuildService();
        var paciente = new Paciente { Bloqueado = true, FechaBloqueo = AhoraFijo.AddDays(-31) };

        var result = policy.EvaluarBloqueo(paciente);

        Assert.True(result.EstaBloqueado);
        Assert.True(result.PlazoVencido);
    }

    [Fact]
    public void EvaluarBloqueo_bloqueado_sin_fecha_se_trata_como_no_vencido()
    {
        var policy = BuildService();
        var paciente = new Paciente { Bloqueado = true, FechaBloqueo = null };

        var result = policy.EvaluarBloqueo(paciente);

        Assert.True(result.EstaBloqueado);
        Assert.False(result.PlazoVencido);
        Assert.Null(result.FechaFinBloqueo);
    }

    [Theory]
    [InlineData(EstadoTurno.Cancelado)]
    [InlineData(EstadoTurno.NoShow)]
    [InlineData(EstadoTurno.Atendido)]
    public void EvaluarCancelacion_turno_terminal_es_NoOp(EstadoTurno estado)
    {
        var policy = BuildService();
        var turno = new Turno { Estado = estado, FechaHora = AhoraFijo.AddHours(1) };

        Assert.Equal(CancelacionResultado.NoOp, policy.EvaluarCancelacion(turno));
    }

    [Fact]
    public void EvaluarCancelacion_dentro_de_24h_es_Tardia()
    {
        var policy = BuildService();
        var turno = new Turno { Estado = EstadoTurno.Pendiente, FechaHora = AhoraFijo.AddHours(12) };

        Assert.Equal(CancelacionResultado.Tardia, policy.EvaluarCancelacion(turno));
    }

    [Fact]
    public void EvaluarCancelacion_a_mas_de_24h_es_ConTiempo()
    {
        var policy = BuildService();
        var turno = new Turno { Estado = EstadoTurno.Confirmado, FechaHora = AhoraFijo.AddHours(48) };

        Assert.Equal(CancelacionResultado.ConTiempo, policy.EvaluarCancelacion(turno));
    }

    [Fact]
    public void EvaluarCancelacion_a_exactamente_24h_no_es_Tardia()
    {
        var policy = BuildService();
        var turno = new Turno { Estado = EstadoTurno.Pendiente, FechaHora = AhoraFijo.AddHours(24) };

        Assert.Equal(CancelacionResultado.ConTiempo, policy.EvaluarCancelacion(turno));
    }

    [Theory]
    [InlineData(EstadoTurno.Cancelado)]
    [InlineData(EstadoTurno.NoShow)]
    [InlineData(EstadoTurno.Atendido)]
    public void EvaluarAusencia_turno_terminal_es_NoOp(EstadoTurno estado)
    {
        var policy = BuildService();
        var turno = new Turno { Estado = estado, FechaHora = AhoraFijo.AddHours(-1) };

        Assert.Equal(AusenciaResultado.NoOp, policy.EvaluarAusencia(turno));
    }

    [Fact]
    public void EvaluarAusencia_turno_futuro_es_invalido()
    {
        var policy = BuildService();
        var turno = new Turno { Estado = EstadoTurno.Pendiente, FechaHora = AhoraFijo.AddHours(2) };

        Assert.Equal(AusenciaResultado.TurnoFuturo, policy.EvaluarAusencia(turno));
    }

    [Fact]
    public void EvaluarAusencia_turno_pasado_y_activo_es_Penalizable()
    {
        var policy = BuildService();
        var turno = new Turno { Estado = EstadoTurno.Confirmado, FechaHora = AhoraFijo.AddHours(-2) };

        Assert.Equal(AusenciaResultado.Penalizable, policy.EvaluarAusencia(turno));
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using TurnosMedicos.Data;
using TurnosMedicos.Models;
using TurnosMedicos.Services;
using Xunit;

namespace TurnosMedicos.Tests;

public class TurnoServiceTests
{
    private static readonly DateTime AhoraFijo = new(2026, 5, 21, 12, 0, 0, DateTimeKind.Utc);

    private static (TurnoService service, AppDbContext ctx, FakeTimeProvider time) BuildService(DateTime? now = null)
    {
        var time = new FakeTimeProvider(now ?? AhoraFijo);
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var ctx = new AppDbContext(options);
        var policy = new NoShowPolicyService(time);
        var service = new TurnoService(ctx, policy, time);
        return (service, ctx, time);
    }

    private static Paciente PacienteActivo(int id = 100) => new()
    {
        Id = id,
        NombreCompleto = "Test",
        DNI = $"DNI{id}",
        Email = "a@b.com",
        Telefono = "x",
        isActive = true
    };

    private static Medico Medico(int id = 99) => new()
    {
        Id = id,
        NombreCompleto = "Doc",
        Especialidad = "x",
        SucursalId = 1
    };

    [Fact]
    public async Task MarcarAusencia_incrementa_NoShowCount_y_cambia_estado_a_NoShow()
    {
        var (service, ctx, _) = BuildService();
        var paciente = PacienteActivo();
        var turno = new Turno
        {
            Id = 1000,
            PacienteId = paciente.Id,
            MedicoId = 1,
            FechaHora = AhoraFijo.AddHours(-2),
            Estado = EstadoTurno.Pendiente
        };
        ctx.Pacientes.Add(paciente);
        ctx.Turnos.Add(turno);
        await ctx.SaveChangesAsync();

        var result = await service.MarcarAusenciaAsync(1000);

        Assert.True(result.Success);
        Assert.Equal(EstadoTurno.NoShow, turno.Estado);
        Assert.Equal(1, paciente.NoShowCount);
    }

    [Fact]
    public async Task CancelarAsync_tardia_penaliza_y_marca_Cancelado()
    {
        var (service, ctx, _) = BuildService();
        var paciente = PacienteActivo();
        var turno = new Turno
        {
            Id = 1001,
            PacienteId = paciente.Id,
            MedicoId = 1,
            FechaHora = AhoraFijo.AddHours(12),
            Estado = EstadoTurno.Pendiente
        };
        ctx.Pacientes.Add(paciente);
        ctx.Turnos.Add(turno);
        await ctx.SaveChangesAsync();

        var result = await service.CancelarAsync(1001);

        Assert.True(result.Success);
        Assert.Equal(EstadoTurno.Cancelado, turno.Estado);
        Assert.Equal(1, paciente.NoShowCount);
    }

    [Fact]
    public async Task CancelarAsync_con_tiempo_no_penaliza_pero_cancela()
    {
        var (service, ctx, _) = BuildService();
        var paciente = PacienteActivo();
        var turno = new Turno
        {
            Id = 1002,
            PacienteId = paciente.Id,
            MedicoId = 1,
            FechaHora = AhoraFijo.AddHours(48),
            Estado = EstadoTurno.Pendiente
        };
        ctx.Pacientes.Add(paciente);
        ctx.Turnos.Add(turno);
        await ctx.SaveChangesAsync();

        var result = await service.CancelarAsync(1002);

        Assert.True(result.Success);
        Assert.Equal(EstadoTurno.Cancelado, turno.Estado);
        Assert.Equal(0, paciente.NoShowCount);
        Assert.False(paciente.Bloqueado);
    }

    [Fact]
    public async Task Tercera_ausencia_bloquea_paciente_con_FechaBloqueo()
    {
        var (service, ctx, _) = BuildService();
        var paciente = PacienteActivo();
        paciente.NoShowCount = 2;
        var turno = new Turno
        {
            Id = 1003,
            PacienteId = paciente.Id,
            MedicoId = 1,
            FechaHora = AhoraFijo.AddHours(-2),
            Estado = EstadoTurno.Pendiente
        };
        ctx.Pacientes.Add(paciente);
        ctx.Turnos.Add(turno);
        await ctx.SaveChangesAsync();

        await service.MarcarAusenciaAsync(1003);

        Assert.Equal(3, paciente.NoShowCount);
        Assert.True(paciente.Bloqueado);
        Assert.Equal(AhoraFijo, paciente.FechaBloqueo);
    }

    [Fact]
    public async Task Doble_MarcarAusencia_no_penaliza_dos_veces()
    {
        var (service, ctx, _) = BuildService();
        var paciente = PacienteActivo();
        var turno = new Turno
        {
            Id = 1004,
            PacienteId = paciente.Id,
            MedicoId = 1,
            FechaHora = AhoraFijo.AddHours(-2),
            Estado = EstadoTurno.Pendiente
        };
        ctx.Pacientes.Add(paciente);
        ctx.Turnos.Add(turno);
        await ctx.SaveChangesAsync();

        await service.MarcarAusenciaAsync(1004);
        await service.MarcarAusenciaAsync(1004);

        Assert.Equal(1, paciente.NoShowCount);
        Assert.Equal(EstadoTurno.NoShow, turno.Estado);
    }

    [Fact]
    public async Task Doble_CancelarAsync_tardia_no_penaliza_dos_veces()
    {
        var (service, ctx, _) = BuildService();
        var paciente = PacienteActivo();
        var turno = new Turno
        {
            Id = 1005,
            PacienteId = paciente.Id,
            MedicoId = 1,
            FechaHora = AhoraFijo.AddHours(12),
            Estado = EstadoTurno.Pendiente
        };
        ctx.Pacientes.Add(paciente);
        ctx.Turnos.Add(turno);
        await ctx.SaveChangesAsync();

        await service.CancelarAsync(1005);
        await service.CancelarAsync(1005);

        Assert.Equal(1, paciente.NoShowCount);
        Assert.Equal(EstadoTurno.Cancelado, turno.Estado);
    }

    [Fact]
    public async Task CrearAsync_desbloquea_paciente_cumplidos_30_dias()
    {
        var (service, ctx, _) = BuildService();
        var paciente = PacienteActivo();
        paciente.Bloqueado = true;
        paciente.NoShowCount = 3;
        paciente.FechaBloqueo = AhoraFijo.AddDays(-31);
        ctx.Pacientes.Add(paciente);
        ctx.Medicos.Add(Medico());
        await ctx.SaveChangesAsync();

        var nuevoTurno = new Turno
        {
            PacienteId = paciente.Id,
            MedicoId = 99,
            FechaHora = AhoraFijo.AddDays(1)
        };

        var result = await service.CrearAsync(nuevoTurno);

        Assert.True(result.Success);
        Assert.False(paciente.Bloqueado);
        Assert.Null(paciente.FechaBloqueo);
        Assert.Equal(0, paciente.NoShowCount);
    }

    [Fact]
    public async Task CrearAsync_rechaza_si_paciente_sigue_bloqueado()
    {
        var (service, ctx, _) = BuildService();
        var paciente = PacienteActivo();
        paciente.Bloqueado = true;
        paciente.NoShowCount = 3;
        paciente.FechaBloqueo = AhoraFijo.AddDays(-10);
        ctx.Pacientes.Add(paciente);
        await ctx.SaveChangesAsync();

        var nuevoTurno = new Turno
        {
            PacienteId = paciente.Id,
            MedicoId = 1,
            FechaHora = AhoraFijo.AddDays(1)
        };

        var result = await service.CrearAsync(nuevoTurno);

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
        Assert.True(paciente.Bloqueado);
    }

    [Fact]
    public async Task CrearAsync_rechaza_paciente_inactivo()
    {
        var (service, ctx, _) = BuildService();
        var paciente = PacienteActivo();
        paciente.isActive = false;
        ctx.Pacientes.Add(paciente);
        await ctx.SaveChangesAsync();

        var nuevoTurno = new Turno
        {
            PacienteId = paciente.Id,
            MedicoId = 1,
            FechaHora = AhoraFijo.AddDays(1)
        };

        var result = await service.CrearAsync(nuevoTurno);

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task CrearAsync_rechaza_fecha_pasada()
    {
        var (service, ctx, _) = BuildService();
        var paciente = PacienteActivo();
        ctx.Pacientes.Add(paciente);
        ctx.Medicos.Add(Medico());
        await ctx.SaveChangesAsync();

        var nuevoTurno = new Turno
        {
            PacienteId = paciente.Id,
            MedicoId = 99,
            FechaHora = AhoraFijo.AddHours(-1)
        };

        var result = await service.CrearAsync(nuevoTurno);

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
    }
}

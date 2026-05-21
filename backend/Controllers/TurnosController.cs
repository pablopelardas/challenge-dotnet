using Microsoft.AspNetCore.Mvc;
using TurnosMedicos.Models;
using TurnosMedicos.Services;

namespace TurnosMedicos.Controllers;

[ApiController]
[Route("[controller]")]
public class TurnosController : ControllerBase
{
    private readonly TurnoService _turnoService;

    public TurnosController(TurnoService turnoService)
    {
        _turnoService = turnoService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var turnos = await _turnoService.ObtenerTodosAsync();
        return Ok(turnos);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var turno = await _turnoService.ObtenerPorIdAsync(id);
        if (turno is null) return NotFound();
        return Ok(turno);
    }

    [HttpPost]
    public async Task<IActionResult> CrearTurno([FromBody] Turno turno)
    {
        var result = await _turnoService.CrearAsync(turno);
        if (!result.Success)
            return StatusCode(result.StatusCode, new { mensaje = result.Error });

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPost("{id}/cancelar")]
    public async Task<IActionResult> CancelarTurno(int id)
    {
        var result = await _turnoService.CancelarAsync(id);
        if (!result.Success)
            return StatusCode(result.StatusCode, new { mensaje = result.Error });

        return Ok(result.Value);
    }

    [HttpPost("{id}/ausencia")]
    public async Task<IActionResult> MarcarAusencia(int id)
    {
        var result = await _turnoService.MarcarAusenciaAsync(id);
        if (!result.Success)
            return StatusCode(result.StatusCode, new { mensaje = result.Error });

        return Ok(result.Value);
    }

    [HttpPut("{id}/estado")]
    public async Task<IActionResult> ActualizarEstado(int id, [FromBody] ActualizarEstadoRequest request)
    {
        var result = await _turnoService.ActualizarEstadoAsync(id, request.Estado);
        if (!result.Success)
            return StatusCode(result.StatusCode, new { mensaje = result.Error });

        return Ok(result.Value);
    }
}

public class ActualizarEstadoRequest
{
    public EstadoTurno Estado { get; set; }
}

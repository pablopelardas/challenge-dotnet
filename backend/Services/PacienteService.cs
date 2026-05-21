using Microsoft.EntityFrameworkCore;
using TurnosMedicos.Data;
using TurnosMedicos.Models;

namespace TurnosMedicos.Services;

public class PacienteService
{
    private readonly AppDbContext _context;

    public PacienteService(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<Paciente>> ObtenerTodosAsync()
    {
        return _context.Pacientes.Where(p => p.isActive).ToListAsync();
    }

    public async Task<Paciente?> ObtenerPorIdAsync(int id)
    {
        return await _context.Pacientes.FindAsync(id);
    }

    public async Task<Paciente> CrearAsync(Paciente paciente)
    {
        paciente.createdAt = DateTime.UtcNow;
        paciente.isActive = true;
        _context.Pacientes.Add(paciente);
        await _context.SaveChangesAsync();
        return paciente;
    }

    public async Task<ServiceResult<Paciente>> ActualizarAsync(int id, Paciente cambios)
    {
        var existing = await _context.Pacientes.FindAsync(id);
        if (existing is null)
            return ServiceResult<Paciente>.Fail("Paciente no encontrado.", 404);

        existing.NombreCompleto = cambios.NombreCompleto;
        existing.DNI = cambios.DNI;
        existing.Email = cambios.Email;
        existing.Telefono = cambios.Telefono;
        await _context.SaveChangesAsync();
        return ServiceResult<Paciente>.Ok(existing);
    }

    public async Task<ServiceResult<Paciente>> EliminarAsync(int id)
    {
        var paciente = await _context.Pacientes.FindAsync(id);
        if (paciente is null)
            return ServiceResult<Paciente>.Fail("Paciente no encontrado.", 404);

        paciente.isActive = false;
        await _context.SaveChangesAsync();
        return ServiceResult<Paciente>.Ok(paciente);
    }
}

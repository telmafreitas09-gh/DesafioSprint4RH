using DesafioSprint4RH.Data;
using DesafioSprint4RH.Entities;
using Microsoft.EntityFrameworkCore;

namespace DesafioSprint4RH.Repositories;

public class PlanejamentoRepository : IPlanejamentoRepository
{
    private readonly AppDbContext _context;
    public PlanejamentoRepository(AppDbContext context) => _context = context;

    public async Task AdicionarColaboradoresAsync(IEnumerable<Colaborador> colaboradores)
    {
        _context.Colaboradores.AddRange(colaboradores);
        await _context.SaveChangesAsync();
    }

    public async Task<List<Colaborador>> ListarColaboradoresPorUsuarioAsync(int usuarioId) =>
        await _context.Colaboradores.Where(c => c.UsuarioId == usuarioId).ToListAsync();

    public async Task AdicionarIndicadorAsync(IndicadorMeta indicador)
    {
        _context.IndicadoresMetas.Add(indicador);
        await _context.SaveChangesAsync();
    }

    public async Task<List<IndicadorMeta>> ListarIndicadoresPorUsuarioAsync(int usuarioId) =>
        await _context.IndicadoresMetas.Where(m => m.UsuarioId == usuarioId).ToListAsync();

    public async Task SubstituirEventosUsuarioAsync(int usuarioId, IEnumerable<EventoCalendarizado> novosEventos)
    {
        var antigos = _context.EventosCalendarizados.Where(e => e.UsuarioId == usuarioId);
        _context.EventosCalendarizados.RemoveRange(antigos);
        _context.EventosCalendarizados.AddRange(novosEventos);
        await _context.SaveChangesAsync();
    }

    public async Task<List<EventoCalendarizado>> ListarEventosPorUsuarioAsync(int usuarioId) =>
        await _context.EventosCalendarizados.Where(e => e.UsuarioId == usuarioId).ToListAsync();
}
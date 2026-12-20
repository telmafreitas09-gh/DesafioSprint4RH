using Microsoft.EntityFrameworkCore;
using Sprint4RH.Data;
using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public class EscalaRepository : IEscalaRepository
    {
        private readonly AppDbContext _context;

        public EscalaRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<EscalaTrabalho>> ObterTodasAsync()
        {
            return await _context.EscalasTrabalho
                .Include(e => e.Funcionario)
                .OrderByDescending(e => e.DataInicioVigencia)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IEnumerable<EscalaTrabalho>> ObterPorFuncionarioAsync(int funcionarioId)
        {
            return await _context.EscalasTrabalho
                .Include(e => e.Funcionario)
                .Where(e => e.FuncionarioId == funcionarioId)
                .OrderByDescending(e => e.DataInicioVigencia)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<EscalaTrabalho?> ObterPorFuncionarioEDataAsync(int funcionarioId, DateOnly dataInicio)
        {
            return await _context.EscalasTrabalho
                .FirstOrDefaultAsync(e => e.FuncionarioId == funcionarioId && e.DataInicioVigencia == dataInicio);
        }

        public async Task AdicionarAsync(EscalaTrabalho escala)
        {
            await _context.EscalasTrabalho.AddAsync(escala);
            await _context.SaveChangesAsync();
        }

        public async Task AtualizarAsync(EscalaTrabalho escala)
        {
            _context.EscalasTrabalho.Update(escala);
            await _context.SaveChangesAsync();
        }
    }
}
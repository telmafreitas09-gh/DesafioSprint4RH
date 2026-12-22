using Microsoft.EntityFrameworkCore;
using Sprint4RH.Data;
using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public class AtestadoRepository : IAtestadoRepository
    {
        private readonly AppDbContext _context;

        public AtestadoRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Atestado>> ObterParaListaDeAfastadosAsync(DateOnly desde, int? analistaId)
        {
            var consulta = _context.Atestados
                .Include(a => a.Funcionario)!.ThenInclude(f => f!.Analista)
                .Where(a => a.Status != "Recusado"
                    && (a.DataRetorno >= desde || (a.ExigeExameRetorno && a.RetornoLiberadoEm == null)));

            if (analistaId != null)
                consulta = consulta.Where(a => a.Funcionario!.AnalistaId == analistaId);

            return await consulta
                .OrderBy(a => a.DataRetorno)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IEnumerable<Atestado>> ObterValidosAsync(int? analistaId)
        {
            var consulta = _context.Atestados
                .Include(a => a.Funcionario)
                .Where(a => a.Status != "Recusado");

            if (analistaId != null)
                consulta = consulta.Where(a => a.Funcionario!.AnalistaId == analistaId);

            return await consulta.AsNoTracking().ToListAsync();
        }

        public async Task<bool> ExisteAsync(int funcionarioId, DateOnly dataInicio, int dias)
        {
            return await _context.Atestados.AnyAsync(a =>
                a.FuncionarioId == funcionarioId && a.DataInicio == dataInicio && a.DiasAfastamento == dias);
        }

        public async Task<Atestado?> ObterPorIdAsync(int id)
        {
            return await _context.Atestados.FindAsync(id);
        }

        public async Task AtualizarAsync(Atestado atestado)
        {
            _context.Atestados.Update(atestado);
            await _context.SaveChangesAsync();
        }

        public async Task AdicionarAsync(Atestado atestado)
        {
            await _context.Atestados.AddAsync(atestado);
            await _context.SaveChangesAsync();
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Sprint4RH.Data;
using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public class VagaRepository : IVagaRepository
    {
        private readonly AppDbContext _context;

        public VagaRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Vaga>> ObterAsync(int? analistaId)
        {
            var consulta = _context.Vagas.Include(v => v.Analista).AsNoTracking();

            if (analistaId != null)
                consulta = consulta.Where(v => v.AnalistaId == analistaId);

            return await consulta
                .OrderBy(v => v.Status == "Aberta" ? 0 : 1)
                .ThenByDescending(v => v.DataAbertura)
                .ToListAsync();
        }

        public async Task<Vaga?> ObterPorIdAsync(int id)
        {
            return await _context.Vagas
                .Include(v => v.Analista)
                .FirstOrDefaultAsync(v => v.Id == id);
        }

        public async Task AdicionarAsync(Vaga vaga)
        {
            await _context.Vagas.AddAsync(vaga);
            await _context.SaveChangesAsync();
        }

        public async Task AtualizarAsync(Vaga vaga)
        {
            _context.Vagas.Update(vaga);
            await _context.SaveChangesAsync();
        }

        public async Task RemoverAsync(Vaga vaga)
        {
            _context.Vagas.Remove(vaga);
            await _context.SaveChangesAsync();
        }
    }
}

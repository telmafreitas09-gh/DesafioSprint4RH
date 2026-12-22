using Microsoft.EntityFrameworkCore;
using Sprint4RH.Data;
using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public class EndomarketingRepository : IEndomarketingRepository
    {
        private readonly AppDbContext _context;

        public EndomarketingRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<AcaoEndomarketing>> ObterVisiveisAsync(int? analistaId, bool somenteAtivas = false)
        {
            var consulta = _context.AcoesEndomarketing.Include(a => a.Analista).AsNoTracking();

            if (analistaId != null)
                consulta = consulta.Where(a => a.AnalistaId == null || a.AnalistaId == analistaId);

            if (somenteAtivas)
                consulta = consulta.Where(a => a.Ativa);

            return await consulta.OrderBy(a => a.DataAcao).ToListAsync();
        }

        public async Task<AcaoEndomarketing?> ObterPorIdAsync(int id)
        {
            return await _context.AcoesEndomarketing
                .Include(a => a.Analista)
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task AdicionarAsync(AcaoEndomarketing acao)
        {
            await _context.AcoesEndomarketing.AddAsync(acao);
            await _context.SaveChangesAsync();
        }

        public async Task AtualizarAsync(AcaoEndomarketing acao)
        {
            _context.AcoesEndomarketing.Update(acao);
            await _context.SaveChangesAsync();
        }

        public async Task RemoverAsync(AcaoEndomarketing acao)
        {
            _context.AcoesEndomarketing.Remove(acao);
            await _context.SaveChangesAsync();
        }
    }
}

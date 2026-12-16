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

        public async Task<IEnumerable<AcaoEndomarketing>> ObterAtivasPorPerfilAsync(string perfil)
        {
            return await _context.AcoesEndomarketing
                .Where(a => a.Ativa && (a.PublicoAlvo == "Todos" || a.PublicoAlvo == perfil))
                .OrderBy(a => a.DataAcao)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IEnumerable<AcaoEndomarketing>> ObterTodasAsync()
        {
            return await _context.AcoesEndomarketing
                .OrderByDescending(a => a.DataAcao)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<AcaoEndomarketing?> ObterPorIdAsync(int id)
        {
            return await _context.AcoesEndomarketing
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
    }
}
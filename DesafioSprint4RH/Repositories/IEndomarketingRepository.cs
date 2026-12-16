using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public interface IEndomarketingRepository
    {
        Task<IEnumerable<AcaoEndomarketing>> ObterAtivasPorPerfilAsync(string perfil);
        Task<IEnumerable<AcaoEndomarketing>> ObterTodasAsync();
        Task<AcaoEndomarketing?> ObterPorIdAsync(int id);
        Task AdicionarAsync(AcaoEndomarketing acao);
        Task AtualizarAsync(AcaoEndomarketing acao);
    }
}
using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public interface IEndomarketingRepository
    {
        // analistaId nulo = todas (gestora); com analista = ações da empresa + as que ela propôs
        Task<IEnumerable<AcaoEndomarketing>> ObterVisiveisAsync(int? analistaId, bool somenteAtivas = false);
        Task<AcaoEndomarketing?> ObterPorIdAsync(int id);
        Task AdicionarAsync(AcaoEndomarketing acao);
        Task AtualizarAsync(AcaoEndomarketing acao);
        Task RemoverAsync(AcaoEndomarketing acao);
    }
}

using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public interface IVagaRepository
    {
        // analistaId nulo = todas as vagas (gestora)
        Task<IEnumerable<Vaga>> ObterAsync(int? analistaId);
        Task<Vaga?> ObterPorIdAsync(int id);
        Task AdicionarAsync(Vaga vaga);
        Task AtualizarAsync(Vaga vaga);
        Task RemoverAsync(Vaga vaga);
    }
}

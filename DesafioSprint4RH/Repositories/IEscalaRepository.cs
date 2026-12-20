using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public interface IEscalaRepository
    {
        Task<IEnumerable<EscalaTrabalho>> ObterTodasAsync();
        Task<IEnumerable<EscalaTrabalho>> ObterPorFuncionarioAsync(int funcionarioId);
        Task<EscalaTrabalho?> ObterPorFuncionarioEDataAsync(int funcionarioId, DateOnly dataInicio);
        Task AdicionarAsync(EscalaTrabalho escala);
        Task AtualizarAsync(EscalaTrabalho escala);
    }
}
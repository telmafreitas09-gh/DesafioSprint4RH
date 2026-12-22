using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public interface IAtestadoRepository
    {
        // Atestados com retorno a partir de uma data ou ainda aguardando exame; analistaId nulo = todos (gestora)
        Task<IEnumerable<Atestado>> ObterParaListaDeAfastadosAsync(DateOnly desde, int? analistaId);
        Task<Atestado?> ObterPorIdAsync(int id);
        Task AtualizarAsync(Atestado atestado);
        // analistaId nulo = todos (gestora); com valor = só a carteira da analista
        Task<IEnumerable<Atestado>> ObterValidosAsync(int? analistaId);
        Task<bool> ExisteAsync(int funcionarioId, DateOnly dataInicio, int dias);
        Task AdicionarAsync(Atestado atestado);
    }
}

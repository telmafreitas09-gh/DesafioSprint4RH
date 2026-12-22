using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public interface IAtestadoRepository
    {
        // Atestados com retorno a partir de uma data ou ainda aguardando exame; analistaId nulo = todos (gestora)
        Task<IEnumerable<Atestado>> ObterParaListaDeAfastadosAsync(DateOnly desde, int? analistaId);
        Task<Atestado?> ObterPorIdAsync(int id);
        Task AtualizarAsync(Atestado atestado);
        Task<IEnumerable<Atestado>> ObterValidosAsync();
        Task<bool> ExisteAsync(int funcionarioId, DateOnly dataInicio, int dias);
        Task AdicionarAsync(Atestado atestado);
    }
}

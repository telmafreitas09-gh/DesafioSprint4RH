using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public interface IFuncionarioRepository
    {
        Task<IEnumerable<Funcionario>> ObterTodosAsync();
        Task<IEnumerable<Funcionario>> ObterAtivosAsync();
        Task<Funcionario?> ObterPorIdAsync(int id);
        Task<bool> CpfExisteAsync(string cpf);
        Task AdicionarAsync(Funcionario funcionario);
        Task AtualizarAsync(Funcionario funcionario);
        Task RemoverAsync(Funcionario funcionario);
    }
}
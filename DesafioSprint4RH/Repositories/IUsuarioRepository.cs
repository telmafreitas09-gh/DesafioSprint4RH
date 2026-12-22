using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public interface IUsuarioRepository
    {
        Task<Usuario?> ObterPorEmailAsync(string email);
        Task<bool> EmailExisteAsync(string email);
        Task AdicionarAsync(Usuario usuario);

        // Analistas da equipe; analistaId informado = só ela mesma
        Task<IEnumerable<Usuario>> ObterAnalistasAsync(int? analistaId = null);
        Task<Usuario?> ObterAnalistaPorIdAsync(int id);
    }
}
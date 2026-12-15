using DesafioSprint4RH.Entities;

namespace DesafioSprint4RH.Repositories;

public interface IUsuarioRepository
{
    Task<bool> EmailExisteAsync(string email);
    Task<Usuario?> ObterPorEmailESenhaAsync(string email, string senhaHash);
    Task AdicionarAsync(Usuario usuario);
}

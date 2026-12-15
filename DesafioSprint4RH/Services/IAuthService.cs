using DesafioSprint4RH.DTOs;

namespace DesafioSprint4RH.Services;

public interface IAuthService
{
    Task<(bool Sucesso, string Mensagem)> RegistrarAsync(RegistroRequest request);
    Task<AuthResponse?> LoginAsync(LoginRequest request);
}
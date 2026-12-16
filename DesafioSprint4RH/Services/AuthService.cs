using System.Security.Cryptography;
using System.Text;
using Sprint4RH.DTOs;
using Sprint4RH.Models;
using Sprint4RH.Repositories;

namespace Sprint4RH.Services
{
    public class AuthService
    {
        private readonly IUsuarioRepository _usuarioRepo;
        private readonly TokenService _tokenService;

        public AuthService(IUsuarioRepository usuarioRepo, TokenService tokenService)
        {
            _usuarioRepo = usuarioRepo;
            _tokenService = tokenService;
        }

        public async Task<AuthResponse> RegistrarAsync(RegistrarUsuarioRequest request)
        {
            var emailNormalizado = request.Email.Trim().ToLower();
            if (await _usuarioRepo.EmailExisteAsync(emailNormalizado))
                throw new InvalidOperationException("Já existe um usuário cadastrado com este e-mail.");

            var perfilValido = request.Perfil.Equals("Gestor", StringComparison.OrdinalIgnoreCase)
                ? "Gestor"
                : "Analista";

            var usuario = new Usuario
            {
                Nome = request.Nome.Trim(),
                Email = emailNormalizado,
                SenhaHash = GerarHash(request.Senha),
                Perfil = perfilValido
            };

            await _usuarioRepo.AdicionarAsync(usuario);
            var (token, expiracao) = _tokenService.GerarToken(usuario);

            return new AuthResponse
            {
                Token = token,
                Expiracao = expiracao,
                Id = usuario.Id,
                Nome = usuario.Nome,
                Email = usuario.Email,
                Perfil = usuario.Perfil
            };
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            var usuario = await _usuarioRepo.ObterPorEmailAsync(request.Email.Trim().ToLower());
            if (usuario == null || usuario.SenhaHash != GerarHash(request.Senha))
                throw new UnauthorizedAccessException("E-mail ou senha inválidos.");

            var (token, expiracao) = _tokenService.GerarToken(usuario);

            return new AuthResponse
            {
                Token = token,
                Expiracao = expiracao,
                Id = usuario.Id,
                Nome = usuario.Nome,
                Email = usuario.Email,
                Perfil = usuario.Perfil
            };
        }

        private static string GerarHash(string senha) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(senha)));
    }
}
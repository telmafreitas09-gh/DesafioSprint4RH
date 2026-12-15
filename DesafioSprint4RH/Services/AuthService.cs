using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DesafioSprint4RH.DTOs;
using DesafioSprint4RH.Entities;
using DesafioSprint4RH.Repositories;
using Microsoft.IdentityModel.Tokens;

namespace DesafioSprint4RH.Services;

public class AuthService : IAuthService
{
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IConfiguration _config;

    public AuthService(IUsuarioRepository usuarioRepository, IConfiguration config)
    {
        _usuarioRepository = usuarioRepository;
        _config = config;
    }

    private static string GerarHash(string senha)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(senha));
        return Convert.ToBase64String(bytes);
    }

    public async Task<(bool Sucesso, string Mensagem)> RegistrarAsync(RegistroRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Senha))
            return (false, "E-mail e senha são obrigatórios.");

        if (await _usuarioRepository.EmailExisteAsync(request.Email.Trim().ToLower()))
            return (false, "E-mail já cadastrado.");

        var usuario = new Usuario
        {
            Nome = string.IsNullOrWhiteSpace(request.Nome) ? "Colaborador RH" : request.Nome.Trim(),
            Email = request.Email.Trim().ToLower(),
            SenhaHash = GerarHash(request.Senha),
            Perfil = request.Perfil == "Admin" ? "Admin" : "Analista"
        };

        await _usuarioRepository.AdicionarAsync(usuario);
        return (true, $"{usuario.Perfil} cadastrado com sucesso.");
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var senhaHash = GerarHash(request.Senha);
        var usuario = await _usuarioRepository.ObterPorEmailESenhaAsync(request.Email.Trim().ToLower(), senhaHash);
        if (usuario == null)
            return null;

        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(_config["Jwt:Key"] ?? "ChaveSecretaSuperSeguraRHPlanner2026!");
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new Claim(ClaimTypes.Email, usuario.Email),
                new Claim(ClaimTypes.Role, usuario.Perfil)
            }),
            Expires = DateTime.UtcNow.AddHours(4),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return new AuthResponse(tokenHandler.WriteToken(token), usuario.Nome, usuario.Email, usuario.Perfil);
    }
}

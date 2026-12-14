namespace DesafioSprint4RH.DTOs;

public record RegistroRequest(string Nome, string Email, string Senha);
public record LoginRequest(string Email, string Senha);
public record AuthResponse(string Token, string Nome, string Email);
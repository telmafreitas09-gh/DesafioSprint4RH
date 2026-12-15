using DesafioSprint4RH.DTOs;
using DesafioSprint4RH.Services;
using Microsoft.AspNetCore.Mvc;

namespace DesafioSprint4RH.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("registrar")]
    public async Task<IActionResult> Registrar([FromBody] RegistroRequest request)
    {
        var (sucesso, mensagem) = await _authService.RegistrarAsync(request);
        if (!sucesso)
            return BadRequest(new { mensagem });

        return Ok(new { mensagem });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var response = await _authService.LoginAsync(request);
        if (response == null)
            return Unauthorized(new { mensagem = "E-mail ou senha inválidos." });

        return Ok(response);
    }
}
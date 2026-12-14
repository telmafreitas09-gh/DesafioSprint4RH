using System.Security.Claims;
using DesafioSprint4RH.DTOs;
using DesafioSprint4RH.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DesafioSprint4RH.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class PlanejamentoController : ControllerBase
{
    private readonly IPlanejamentoService _service;

    public PlanejamentoController(IPlanejamentoService service)
    {
        _service = service;
    }

    private int ObterUsuarioId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("colaboradores/sincronizar")]
    public async Task<IActionResult> SincronizarColaboradores([FromQuery] int quantidade = 50)
    {
        int total = await _service.SincronizarColaboradoresExternosAsync(ObterUsuarioId(), quantidade);
        return Ok(new { mensagem = $"{total} colaboradores importados da API externa com sucesso." });
    }

    [HttpPost("indicadores/calcular")]
    public async Task<IActionResult> CalcularMeta([FromBody] CalculoMetaRequest request)
    {
        var resultado = await _service.CalcularSugestaoMetaAsync(
            ObterUsuarioId(), request.NomeIndicador, request.MenorEMelhor, request.ValoresMensais);
        return Ok(resultado);
    }

    [HttpPost("eventos/gerar-orcamento")]
    public async Task<IActionResult> GerarOrcamentoEventos([FromQuery] decimal reajustePercentual = 5)
    {
        var eventos = await _service.GerarOrcamentoEventosAsync(ObterUsuarioId(), reajustePercentual);
        return Ok(eventos);
    }

    [HttpGet("resumo-anual")]
    public async Task<IActionResult> ObterResumoAnual()
    {
        var resumo = await _service.ObterResumoAnualAsync(ObterUsuarioId());
        return Ok(resumo);
    }
}
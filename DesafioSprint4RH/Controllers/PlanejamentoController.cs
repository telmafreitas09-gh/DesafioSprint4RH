using System.Security.Claims;
using DesafioSprint4RH.Data;
using DesafioSprint4RH.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DesafioSprint4RH.Controllers;

[Authorize] // Exige token JWT em todas as rotas
[ApiController]
[Route("api/[controller]")]
public class PlanejamentoController : ControllerBase
{
    private readonly PlanejamentoService _service;
    private readonly AppDbContext _context;

    public PlanejamentoController(PlanejamentoService service, AppDbContext context)
    {
        _service = service;
        _context = context;
    }

    private int ObterUsuarioId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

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
        int userId = ObterUsuarioId();
        var metas = await _context.IndicadoresMetas.Where(m => m.UsuarioId == userId).ToListAsync();
        var eventos = await _context.EventosCalendarizados.Where(e => e.UsuarioId == userId).ToListAsync();
        decimal totalEventos = eventos.Sum(e => e.OrcamentoTotalPrevisto);

        return Ok(new { metas, eventos, orcamentoTotalEventos = totalEventos });
    }
}

public record CalculoMetaRequest(string NomeIndicador, bool MenorEMelhor, List<decimal> ValoresMensais);

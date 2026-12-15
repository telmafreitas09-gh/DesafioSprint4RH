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
        try
        {
            int total = await _service.SincronizarColaboradoresExternosAsync(ObterUsuarioId(), quantidade);
            return Ok(new { mensagem = $"{total} colaboradores importados da API externa com sucesso." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
    }

    [HttpPost("colaboradores/importar-excel")]
    public async Task<IActionResult> ImportarExcel(IFormFile arquivo)
    {
        try
        {
            using var stream = arquivo?.OpenReadStream() ?? Stream.Null;
            int total = await _service.ImportarColaboradoresExcelAsync(ObterUsuarioId(), stream);
            return Ok(new { mensagem = $"{total} colaboradores importados da planilha Excel com sucesso!" });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
    }

    [HttpDelete("colaboradores/limpar")]
    public async Task<IActionResult> LimparColaboradores()
    {
        int total = await _service.LimparBaseColaboradoresAsync(ObterUsuarioId());
        return Ok(new { mensagem = $"{total} colaboradores removidos da base." });
    }

    [HttpPost("indicadores/calcular")]
    public async Task<IActionResult> CalcularMeta([FromBody] CalculoMetaRequest request)
    {
        try
        {
            var resultado = await _service.CalcularSugestaoMetaAsync(
                ObterUsuarioId(), request.NomeIndicador, request.MenorEMelhor, request.ValoresMensais);
            return Ok(resultado);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
    }

    [HttpDelete("indicadores/{id}")]
    public async Task<IActionResult> ExcluirIndicador(int id)
    {
        try
        {
            bool isAdmin = User.IsInRole("Admin");
            var removido = await _service.ExcluirIndicadorAsync(ObterUsuarioId(), isAdmin, id);
            if (!removido)
                return NotFound(new { mensagem = "Indicador não encontrado." });

            return Ok(new { mensagem = "Indicador excluído com sucesso!" });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }

    [HttpPost("eventos/gerar-orcamento")]
    public async Task<IActionResult> GerarOrcamentoEventos([FromQuery] decimal reajustePercentual = 5)
    {
        try
        {
            var eventos = await _service.GerarOrcamentoEventosAsync(ObterUsuarioId(), reajustePercentual);
            return Ok(eventos);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
    }

    [HttpGet("resumo-anual")]
    public async Task<IActionResult> ObterResumoAnual()
    {
        var resumo = await _service.ObterResumoAnualAsync(ObterUsuarioId());
        return Ok(resumo);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("gestor/consolidado")]
    public async Task<IActionResult> ObterConsolidadoGestor()
    {
        var consolidado = await _service.ObterConsolidadoGestorAsync();
        return Ok(consolidado);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("gestor/metas/{id}/aprovar")]
    public async Task<IActionResult> AprovarMeta(int id, [FromBody] AprovarMetaRequest request)
    {
        var aprovado = await _service.AprovarMetaAsync(id, request.ValorAprovado);
        if (!aprovado)
            return NotFound(new { mensagem = "Indicador não encontrado." });

        return Ok(new { mensagem = "Meta oficial aprovada pelo Gestor!" });
    }
}
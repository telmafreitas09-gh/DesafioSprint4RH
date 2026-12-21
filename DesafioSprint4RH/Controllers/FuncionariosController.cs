using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sprint4RH.DTOs;
using Sprint4RH.Services;

namespace Sprint4RH.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FuncionariosController : BaseApiController
    {
        private readonly FuncionarioService _funcService;

        public FuncionariosController(FuncionarioService funcService)
        {
            _funcService = funcService;
        }

        // Visão Analista: colaboradores ativos da carteira dela, sem salários, benefícios e avaliação
        [HttpGet("visao-analista")]
        public async Task<IActionResult> ListarVisaoAnalista()
        {
            var lista = await _funcService.ListarVisaoAnalistaAsync(ObterUsuarioId());
            return Ok(lista);
        }

        // Visão Gestor: ficha completa com folha salarial, benefícios e avaliação
        [HttpGet("visao-gestor")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> ListarVisaoGestor()
        {
            var lista = await _funcService.ListarVisaoGestorAsync();
            return Ok(lista);
        }

        // Visão Gestor: indicadores consolidados para o Dashboard estratégico
        [HttpGet("dashboard-gestor")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> ObterDashboardGestor()
        {
            var indicadores = await _funcService.ObterIndicadoresDashboardAsync();
            return Ok(indicadores);
        }

        // Cadastro de colaborador (gestora e analista; dados financeiros só pela gestora)
        [HttpPost]
        public async Task<IActionResult> Cadastrar([FromBody] CriarFuncionarioRequest request)
        {
            try
            {
                var criado = await _funcService.CadastrarAsync(request, EhGestor(), ObterUsuarioId());
                return Ok(criado);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
        }

        // Edição de colaborador (gestora e analista; dados financeiros só pela gestora)
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Atualizar(int id, [FromBody] AtualizarFuncionarioRequest request)
        {
            try
            {
                var atualizado = await _funcService.AtualizarAsync(id, request, EhGestor(), ObterUsuarioId());
                return Ok(atualizado);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { erro = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { erro = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
        }

        // Exclusão definitiva do colaborador (exclusivo Gestor)
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> Excluir(int id)
        {
            try
            {
                await _funcService.ExcluirAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { erro = ex.Message });
            }
        }

        // Inativar ou reativar colaborador (exclusivo Gestor)
        [HttpPatch("{id:int}/status")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> AlterarStatus(int id, [FromBody] AlterarStatusRequest request)
        {
            try
            {
                var atualizado = await _funcService.AlterarStatusAsync(id, request.Ativo);
                return Ok(atualizado);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { erro = ex.Message });
            }
        }
    }
}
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

        // Visão Analista: consulta colaboradores ativos sem expor salários ou CPF
        [HttpGet("visao-analista")]
        public async Task<IActionResult> ListarVisaoAnalista()
        {
            var lista = await _funcService.ListarVisaoAnalistaAsync();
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

        // Cadastro de colaborador (preenche endereço automaticamente via BrasilAPI CEP)
        [HttpPost]
        public async Task<IActionResult> Cadastrar([FromBody] CriarFuncionarioRequest request)
        {
            try
            {
                var criado = await _funcService.CadastrarAsync(request);
                return Ok(criado);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
        }

        // Atualização contratual, salarial, desempenho ou desligamento (exclusivo Gestor)
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> Atualizar(int id, [FromBody] AtualizarFuncionarioRequest request)
        {
            try
            {
                var atualizado = await _funcService.AtualizarAsync(id, request);
                return Ok(atualizado);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { erro = ex.Message });
            }
        }
    }
}
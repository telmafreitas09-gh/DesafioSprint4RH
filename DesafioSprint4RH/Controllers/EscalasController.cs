using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sprint4RH.DTOs;
using Sprint4RH.Services;

namespace Sprint4RH.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EscalasController : BaseApiController
    {
        private readonly EscalaService _escalaService;

        public EscalasController(EscalaService escalaService)
        {
            _escalaService = escalaService;
        }

        // Visão Gestor: define escala validando regime 5x2 a partir de 16/12/2026 e feriados
        [HttpPost]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> CriarEscala([FromBody] CriarEscalaRequest request)
        {
            try
            {
                var criada = await _escalaService.CriarEscalaAsync(request);
                return Ok(criada);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { erro = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
        }

        // Visão Analista e Gestor: consulta quadro geral de escalas vigentes
        [HttpGet]
        public async Task<IActionResult> ListarTodas()
        {
            var escalas = await _escalaService.ListarTodasAsync();
            return Ok(escalas);
        }

        // Verifica o domingo de folga exigido por lei para cada colaborador
        [HttpGet("situacao-domingo")]
        public async Task<IActionResult> SituacaoDomingo()
        {
            var situacao = await _escalaService.VerificarDomingosAsync();
            return Ok(situacao);
        }

        // Consulta histórico de escalas de um colaborador específico
        [HttpGet("funcionario/{funcionarioId:int}")]
        public async Task<IActionResult> ListarPorFuncionario(int funcionarioId)
        {
            var escalas = await _escalaService.ListarPorFuncionarioAsync(funcionarioId);
            return Ok(escalas);
        }
    }
}
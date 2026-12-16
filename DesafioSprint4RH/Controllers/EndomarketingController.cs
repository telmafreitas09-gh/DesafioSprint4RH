using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sprint4RH.DTOs;
using Sprint4RH.Services;

namespace Sprint4RH.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EndomarketingController : BaseApiController
    {
        private readonly EndomarketingService _endoService;

        public EndomarketingController(EndomarketingService endoService)
        {
            _endoService = endoService;
        }

        // Visão Gestor: cria nova ação ou campanha de endomarketing
        [HttpPost]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> CriarAcao([FromBody] CriarAcaoEndomarketingRequest request)
        {
            var criada = await _endoService.CriarAcaoAsync(request);
            return Ok(criada);
        }

        // Visão Analista e Gestor: lista campanhas segmentadas pelo perfil logado
        [HttpGet]
        public async Task<IActionResult> ListarAcoes()
        {
            var acoes = await _endoService.ListarPorPerfilAsync(ObterPerfilAutenticado());
            return Ok(acoes);
        }

        // Visão Analista e Gestor: confirma engajamento/participação na campanha
        [HttpPost("{id:int}/participar")]
        public async Task<IActionResult> ConfirmarParticipacao(int id)
        {
            try
            {
                var atualizada = await _endoService.ConfirmarParticipacaoAsync(id);
                return Ok(atualizada);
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

        // Visão Gestor: encerra uma ação de endomarketing
        [HttpPatch("{id:int}/encerrar")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> EncerrarAcao(int id)
        {
            try
            {
                await _endoService.EncerrarAcaoAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { erro = ex.Message });
            }
        }
    }
}

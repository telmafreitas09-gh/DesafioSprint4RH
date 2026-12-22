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

        // GET: api/endomarketing (gestora vê todas; analista vê as da empresa e as que propôs)
        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            return Ok(await _endoService.ListarAsync(FiltroAnalista()));
        }

        // GET: api/endomarketing/orcamento-anual (só ações aprovadas entram no total)
        [HttpGet("orcamento-anual")]
        public async Task<IActionResult> ObterOrcamentoAnual()
        {
            return Ok(await _endoService.OrcamentoAnualAsync(FiltroAnalista()));
        }

        // POST: api/endomarketing (da analista fica Pendente; da gestora já nasce Aprovada)
        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] CriarAcaoEndomarketingRequest request)
        {
            try
            {
                return Ok(await _endoService.CriarAsync(request, EhGestor(), ObterUsuarioId()));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
        }

        // PATCH: api/endomarketing/{id}/validacao (gestora aprova ou recusa)
        [HttpPatch("{id:int}/validacao")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> Validar(int id, [FromBody] ValidarAcaoRequest request)
        {
            try
            {
                return Ok(await _endoService.ValidarAsync(id, request.Aprovar));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { erro = ex.Message });
            }
        }

        // DELETE: api/endomarketing/{id} (exclusivo Gestor)
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> Remover(int id)
        {
            try
            {
                await _endoService.RemoverAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { erro = ex.Message });
            }
        }
    }
}

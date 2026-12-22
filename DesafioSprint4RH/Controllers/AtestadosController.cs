using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sprint4RH.DTOs;
using Sprint4RH.Services;

namespace Sprint4RH.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AtestadosController : BaseApiController
    {
        private readonly AtestadoService _atestadoService;

        public AtestadosController(AtestadoService atestadoService)
        {
            _atestadoService = atestadoService;
        }

        // POST: api/atestados (analista registra o atestado de alguém da carteira dela)
        [HttpPost]
        public async Task<IActionResult> Registrar([FromForm] AtestadoUploadDto dto)
        {
            try
            {
                return Ok(await _atestadoService.RegistrarAsync(dto, EhGestor(), ObterUsuarioId()));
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

        // GET: api/atestados/afastados (quem está afastado e a data de liberação do retorno)
        [HttpGet("afastados")]
        public async Task<IActionResult> ListarAfastados()
        {
            return Ok(await _atestadoService.ListarAfastamentosAsync(FiltroAnalista()));
        }

        // PATCH: api/atestados/{id}/liberar-retorno (gestora libera o retorno após o exame)
        [HttpPatch("{id:int}/liberar-retorno")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> LiberarRetorno(int id)
        {
            try
            {
                await _atestadoService.LiberarRetornoAsync(id);
                return NoContent();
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

        // GET: api/atestados/resumo-gerencial (totais e dias de afastamento por área)
        [HttpGet("resumo-gerencial")]
        public async Task<IActionResult> ObterResumoGerencial()
        {
            return Ok(await _atestadoService.ResumoAsync(FiltroAnalista()));
        }
    }
}

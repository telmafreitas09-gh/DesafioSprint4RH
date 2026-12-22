using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sprint4RH.DTOs;
using Sprint4RH.Services;

namespace Sprint4RH.Controllers
{
    // Vagas: a gestora abre e envia para uma analista; cada analista vê o próprio quadro de vagas
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class VagasController : BaseApiController
    {
        private readonly VagaService _vagaService;

        public VagasController(VagaService vagaService)
        {
            _vagaService = vagaService;
        }

        // GET: api/vagas (gestora: todas; analista: as dela)
        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            return Ok(await _vagaService.ListarAsync(FiltroAnalista()));
        }

        // GET: api/vagas/resumo-analistas (indicador dos cartões; analista recebe só o dela)
        [HttpGet("resumo-analistas")]
        public async Task<IActionResult> ResumoPorAnalista()
        {
            return Ok(await _vagaService.ResumoPorAnalistaAsync(FiltroAnalista()));
        }

        // POST: api/vagas (gestora abre e escolhe a analista)
        [HttpPost]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> Criar([FromBody] CriarVagaRequest request)
        {
            try
            {
                return Ok(await _vagaService.CriarAsync(request));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
        }

        // PATCH: api/vagas/{id}/cancelar (gestora encerra o saldo restante)
        [HttpPatch("{id:int}/cancelar")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> Cancelar(int id)
        {
            try
            {
                return Ok(await _vagaService.CancelarAsync(id));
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

        // DELETE: api/vagas/{id} (exclusivo Gestor; os contratados permanecem)
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> Excluir(int id)
        {
            try
            {
                await _vagaService.ExcluirAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { erro = ex.Message });
            }
        }
    }
}
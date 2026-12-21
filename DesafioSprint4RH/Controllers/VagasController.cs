using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sprint4RH.Data;
using Sprint4RH.DTOs;
using Sprint4RH.Models;

namespace Sprint4RH.Controllers
{
    // Vagas de emprego: cada analista gerencia as suas; a gestora vê todas, separadas por analista
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class VagasController : BaseApiController
    {
        private readonly AppDbContext _context;

        public VagasController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/vagas
        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var consulta = _context.Vagas.Include(v => v.Analista).AsQueryable();

            var analistaId = FiltroAnalista();
            if (analistaId != null)
                consulta = consulta.Where(v => v.AnalistaId == analistaId);

            var vagas = await consulta
                .OrderBy(v => v.Status == "Aberta" ? 0 : 1)
                .ThenByDescending(v => v.DataAbertura)
                .ToListAsync();

            return Ok(vagas.Select(Mapear));
        }

        // GET: api/vagas/resumo-analistas (indicador vagas x tempo de fechamento)
        // Gestora recebe a equipe toda; a analista recebe só o próprio resumo
        [HttpGet("resumo-analistas")]
        public async Task<IActionResult> ResumoPorAnalista()
        {
            var hoje = DateOnly.FromDateTime(DateTime.Today);
            var filtro = FiltroAnalista();
            var analistas = await _context.Usuarios
                .Where(u => u.Perfil == "Analista" && (filtro == null || u.Id == filtro))
                .OrderBy(u => u.Nome)
                .ToListAsync();
            var vagas = await _context.Vagas.ToListAsync();

            bool NoMes(DateOnly? data) => data.HasValue && data.Value.Year == hoje.Year && data.Value.Month == hoje.Month;

            var resumo = analistas.Select(a =>
            {
                var minhas = vagas.Where(v => v.AnalistaId == a.Id).ToList();
                var fechadas = minhas.Where(v => v.Status == "Fechada" && v.DiasParaFechar.HasValue).ToList();

                return new ResumoVagasAnalistaResponse
                {
                    AnalistaId = a.Id,
                    AnalistaNome = a.Nome,
                    AnalistaEmail = a.Email,
                    AbertasNoMes = minhas.Count(v => NoMes(v.DataAbertura)),
                    FechadasNoMes = fechadas.Count(v => NoMes(v.DataFechamento)),
                    EmAberto = minhas.Count(v => v.Status == "Aberta"),
                    TempoMedioFechamento = fechadas.Count > 0
                        ? Math.Round(fechadas.Average(v => v.DiasParaFechar!.Value), 1)
                        : null
                };
            });

            return Ok(resumo);
        }

        // POST: api/vagas (a analista abre vaga para si; a gestora escolhe a analista)
        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] CriarVagaRequest request)
        {
            var analistaId = EhGestor() ? request.AnalistaId : ObterUsuarioId();

            var analista = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == analistaId && u.Perfil == "Analista");
            if (analista == null)
                return BadRequest(new { erro = "Escolha a analista responsável pela vaga." });

            if (request.DataAbertura > DateOnly.FromDateTime(DateTime.Today))
                return BadRequest(new { erro = "A data de abertura não pode estar no futuro." });

            var vaga = new Vaga
            {
                Cargo = request.Cargo.Trim(),
                Area = request.Area.Trim(),
                Posicoes = request.Posicoes,
                DataAbertura = request.DataAbertura,
                Status = "Aberta",
                AnalistaId = analista.Id,
                Analista = analista
            };

            _context.Vagas.Add(vaga);
            await _context.SaveChangesAsync();

            return Ok(Mapear(vaga));
        }

        // A vaga fecha sozinha quando o saldo zera: cada colaborador cadastrado pela vaga preenche uma posição
        // (ver FuncionarioService.PreencherVagaAsync)

        // PATCH: api/vagas/{id}/cancelar (encerra o saldo restante; vaga cancelada não entra no tempo médio)
        [HttpPatch("{id:int}/cancelar")]
        public async Task<IActionResult> Cancelar(int id)
        {
            var vaga = await BuscarVagaPermitidaAsync(id);
            if (vaga == null)
                return NotFound(new { erro = "Vaga não encontrada." });

            if (vaga.Status != "Aberta")
                return BadRequest(new { erro = "Só é possível cancelar uma vaga aberta." });

            vaga.Status = "Cancelada";
            vaga.DataFechamento = null;
            await _context.SaveChangesAsync();

            return Ok(Mapear(vaga));
        }

        // DELETE: api/vagas/{id} (exclusivo Gestor)
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> Excluir(int id)
        {
            var vaga = await _context.Vagas.FindAsync(id);
            if (vaga == null)
                return NotFound(new { erro = "Vaga não encontrada." });

            _context.Vagas.Remove(vaga);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // A analista só mexe nas próprias vagas; a gestora em qualquer uma
        private async Task<Vaga?> BuscarVagaPermitidaAsync(int id)
        {
            var vaga = await _context.Vagas.Include(v => v.Analista).FirstOrDefaultAsync(v => v.Id == id);
            var analistaId = FiltroAnalista();

            if (vaga == null || (analistaId != null && vaga.AnalistaId != analistaId))
                return null;

            return vaga;
        }

        private static VagaResponse Mapear(Vaga v)
        {
            var hoje = DateOnly.FromDateTime(DateTime.Today);

            return new VagaResponse
            {
                Id = v.Id,
                Cargo = v.Cargo,
                Area = v.Area,
                Posicoes = v.Posicoes,
                PosicoesPreenchidas = v.PosicoesPreenchidas,
                Saldo = v.Saldo,
                DataAbertura = v.DataAbertura,
                DataFechamento = v.DataFechamento,
                Status = v.Status,
                DiasParaFechar = v.DiasParaFechar,
                DiasEmAberto = v.Status == "Aberta" ? hoje.DayNumber - v.DataAbertura.DayNumber : 0,
                AnalistaId = v.AnalistaId,
                AnalistaNome = v.Analista?.Nome ?? string.Empty
            };
        }
    }
}

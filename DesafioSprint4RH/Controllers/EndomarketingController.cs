using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sprint4RH.Data;
using Sprint4RH.Models;

namespace Sprint4RH.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EndomarketingController : ControllerBase
    {
        private readonly AppDbContext _context;

        public EndomarketingController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/endomarketing (lista todas as ações cadastradas no banco)
        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var acoes = await _context.AcoesEndomarketing
                .OrderBy(a => a.Id)
                .ToListAsync();

            return Ok(acoes);
        }

        // GET: api/endomarketing/orcamento-anual (cálculo dinâmico baseado nos funcionários ativos)
        [HttpGet("orcamento-anual")]
        public async Task<IActionResult> ObterOrcamentoAnual()
        {
            var ativos = await _context.Funcionarios
                .Where(f => f.Ativo)
                .ToListAsync();

            var totalAtivos = ativos.Count;
            var mulheres = ativos.Count(f =>
                !string.IsNullOrWhiteSpace(f.Genero) &&
                f.Genero.Equals("Feminino", StringComparison.OrdinalIgnoreCase));
            var maes = ativos.Count(f => f.EhMae);
            var pais = ativos.Count(f => f.EhPai);

            var campanhas = new[]
            {
                new { Titulo = "Dia das Mulheres", Mes = "Março", Publico = "Mulheres", Elegiveis = mulheres, CustoPorPessoa = 65m },
                new { Titulo = "Dia das Mães", Mes = "Maio", Publico = "Mães", Elegiveis = maes, CustoPorPessoa = 90m },
                new { Titulo = "Dia dos Pais", Mes = "Agosto", Publico = "Pais", Elegiveis = pais, CustoPorPessoa = 90m },
                new { Titulo = "Confraternização de Fim de Ano", Mes = "Dezembro", Publico = "Todos", Elegiveis = totalAtivos, CustoPorPessoa = 180m }
            }
            .Select(c => new
            {
                c.Titulo,
                c.Mes,
                c.Publico,
                c.Elegiveis,
                c.CustoPorPessoa,
                OrcamentoTotal = c.Elegiveis * c.CustoPorPessoa
            })
            .ToList();

            return Ok(new
            {
                TotalAtivos = totalAtivos,
                TotalCampanhas = campanhas.Count,
                OrcamentoAnualTotal = campanhas.Sum(c => c.OrcamentoTotal),
                Campanhas = campanhas
            });
        }

        // POST: api/endomarketing (cadastra uma nova ação)
        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] AcaoEndomarketing acao)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            _context.AcoesEndomarketing.Add(acao);
            await _context.SaveChangesAsync();

            return Ok(acao);
        }

        // DELETE: api/endomarketing/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Remover(int id)
        {
            var acao = await _context.AcoesEndomarketing.FindAsync(id);
            if (acao == null)
                return NotFound("Ação de endomarketing não encontrada.");

            _context.AcoesEndomarketing.Remove(acao);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
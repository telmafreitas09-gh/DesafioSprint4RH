using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sprint4RH.Data;
using Sprint4RH.DTOs;
using Sprint4RH.Models;

namespace Sprint4RH.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EndomarketingController : BaseApiController
    {
        private static readonly string[] PublicosValidos = { "Todos", "Mulheres", "Mães", "Pais" };

        private readonly AppDbContext _context;

        public EndomarketingController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/endomarketing (ações com elegíveis e custo calculados)
        // Gestora vê todas; analista vê as da empresa e as que ela propôs
        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var acoes = await AcoesVisiveis()
                .OrderBy(a => a.DataAcao)
                .ToListAsync();

            var contagem = await ContarPublicosAsync();

            return Ok(acoes.Select(a => MontarResumo(a, contagem)));
        }

        // GET: api/endomarketing/orcamento-anual
        // Só ações aprovadas pela gestora entram no orçamento; as pendentes aparecem à parte
        [HttpGet("orcamento-anual")]
        public async Task<IActionResult> ObterOrcamentoAnual()
        {
            var acoesAtivas = await AcoesVisiveis()
                .Where(a => a.Ativa)
                .OrderBy(a => a.DataAcao)
                .ToListAsync();

            var contagem = await ContarPublicosAsync();
            var resumos = acoesAtivas.Select(a => MontarResumo(a, contagem)).ToList();
            var aprovadas = resumos.Where(c => c.Status == "Aprovada").ToList();
            var pendentes = resumos.Where(c => c.Status == "Pendente").ToList();

            return Ok(new
            {
                TotalAtivos = contagem["Todos"],
                TotalCampanhas = aprovadas.Count,
                OrcamentoAnualTotal = aprovadas.Sum(c => c.OrcamentoTotal),
                Campanhas = aprovadas,
                TotalPendentes = pendentes.Count,
                OrcamentoPendente = pendentes.Sum(c => c.OrcamentoTotal)
            });
        }

        // POST: api/endomarketing (analista ou gestora cadastram)
        // Ação da analista fica Pendente até a gestora validar; a da gestora já nasce Aprovada
        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] CriarAcaoEndomarketingRequest request)
        {
            var publico = PublicosValidos.FirstOrDefault(p =>
                p.Equals(request.PublicoAlvo?.Trim(), StringComparison.OrdinalIgnoreCase));

            if (publico == null)
                return BadRequest(new { erro = "Público inválido. Use: Todos, Mulheres, Mães ou Pais." });

            var acao = new AcaoEndomarketing
            {
                Titulo = request.Titulo.Trim(),
                Descricao = request.Descricao.Trim(),
                Categoria = request.Categoria.Trim(),
                DataAcao = request.DataAcao,
                PublicoAlvo = publico,
                CustoPorPessoa = request.CustoPorPessoa,
                Status = EhGestor() ? "Aprovada" : "Pendente",
                AnalistaId = EhGestor() ? null : ObterUsuarioId(),
                Ativa = true
            };

            _context.AcoesEndomarketing.Add(acao);
            await _context.SaveChangesAsync();
            await _context.Entry(acao).Reference(a => a.Analista).LoadAsync();

            var contagem = await ContarPublicosAsync();
            return Ok(MontarResumo(acao, contagem));
        }

        // PATCH: api/endomarketing/{id}/validacao (gestora aprova ou recusa)
        [HttpPatch("{id}/validacao")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> Validar(int id, [FromBody] ValidarAcaoRequest request)
        {
            var acao = await _context.AcoesEndomarketing
                .Include(a => a.Analista)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (acao == null)
                return NotFound(new { erro = "Ação de endomarketing não encontrada." });

            acao.Status = request.Aprovar ? "Aprovada" : "Recusada";
            await _context.SaveChangesAsync();

            var contagem = await ContarPublicosAsync();
            return Ok(MontarResumo(acao, contagem));
        }

        // DELETE: api/endomarketing/{id} (exclusivo Gestor)
        [HttpDelete("{id}")]
        [Authorize(Roles = "Gestor")]
        public async Task<IActionResult> Remover(int id)
        {
            var acao = await _context.AcoesEndomarketing.FindAsync(id);
            if (acao == null)
                return NotFound(new { erro = "Ação de endomarketing não encontrada." });

            _context.AcoesEndomarketing.Remove(acao);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Filtro por perfil: analista não enxerga ações propostas por outras analistas
        private IQueryable<AcaoEndomarketing> AcoesVisiveis()
        {
            var consulta = _context.AcoesEndomarketing.Include(a => a.Analista).AsQueryable();
            var analistaId = FiltroAnalista();

            return analistaId == null
                ? consulta
                : consulta.Where(a => a.AnalistaId == null || a.AnalistaId == analistaId);
        }

        // Quantos colaboradores ativos existem em cada público
        private async Task<Dictionary<string, int>> ContarPublicosAsync()
        {
            var ativos = await _context.Funcionarios.Where(f => f.Ativo).ToListAsync();

            return new Dictionary<string, int>
            {
                ["Todos"] = ativos.Count,
                ["Mulheres"] = ativos.Count(f => f.Genero.Equals("Feminino", StringComparison.OrdinalIgnoreCase)),
                ["Mães"] = ativos.Count(f => f.EhMae),
                ["Pais"] = ativos.Count(f => f.EhPai)
            };
        }

        private static ResumoAcao MontarResumo(AcaoEndomarketing a, Dictionary<string, int> contagem)
        {
            var elegiveis = contagem.TryGetValue(a.PublicoAlvo, out var total) ? total : contagem["Todos"];
            var mes = a.DataAcao.ToString("MMMM", new CultureInfo("pt-BR"));

            return new ResumoAcao
            {
                Id = a.Id,
                Titulo = a.Titulo,
                Descricao = a.Descricao,
                Categoria = a.Categoria,
                DataAcao = a.DataAcao,
                Mes = char.ToUpper(mes[0]) + mes[1..],
                Publico = a.PublicoAlvo,
                Elegiveis = elegiveis,
                CustoPorPessoa = a.CustoPorPessoa,
                OrcamentoTotal = elegiveis * a.CustoPorPessoa,
                Status = a.Status,
                PropostaPor = a.Analista?.Nome ?? "Gestora",
                Ativa = a.Ativa
            };
        }

        private class ResumoAcao
        {
            public int Id { get; set; }
            public string Titulo { get; set; } = string.Empty;
            public string Descricao { get; set; } = string.Empty;
            public string Categoria { get; set; } = string.Empty;
            public DateTime DataAcao { get; set; }
            public string Mes { get; set; } = string.Empty;
            public string Publico { get; set; } = string.Empty;
            public int Elegiveis { get; set; }
            public decimal CustoPorPessoa { get; set; }
            public decimal OrcamentoTotal { get; set; }
            public string Status { get; set; } = string.Empty;
            public string PropostaPor { get; set; } = string.Empty;
            public bool Ativa { get; set; }
        }
    }
}

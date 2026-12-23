using System.Globalization;
using Sprint4RH.DTOs;
using Sprint4RH.Models;
using Sprint4RH.Repositories;

namespace Sprint4RH.Services
{
    // Regras do endomarketing: público elegível, orçamento e validação da gestora
    public class EndomarketingService
    {
        private static readonly string[] PublicosValidos = { "Todos", "Mulheres", "Mães", "Pais" };

        private readonly IEndomarketingRepository _endoRepo;
        private readonly IFuncionarioRepository _funcRepo;

        public EndomarketingService(IEndomarketingRepository endoRepo, IFuncionarioRepository funcRepo)
        {
            _endoRepo = endoRepo;
            _funcRepo = funcRepo;
        }

        public async Task<IEnumerable<AcaoEndomarketingResponse>> ListarAsync(int? analistaId)
        {
            var acoes = await _endoRepo.ObterVisiveisAsync(analistaId);
            var contagem = await ContarPublicosAsync(analistaId);
            return acoes.Select(a => Mapear(a, contagem)).ToList();
        }

        public async Task<OrcamentoAnualResponse> OrcamentoAnualAsync(int? analistaId)
        {
            var acoes = await _endoRepo.ObterVisiveisAsync(analistaId, somenteAtivas: true);
            var contagem = await ContarPublicosAsync(analistaId);

            var resumos = acoes.Select(a => Mapear(a, contagem)).ToList();
            var aprovadas = resumos.Where(c => c.Status == "Aprovada").ToList();
            var pendentes = resumos.Where(c => c.Status == "Pendente").ToList();

            return new OrcamentoAnualResponse
            {
                TotalAtivos = contagem["Todos"],
                TotalCampanhas = aprovadas.Count,
                OrcamentoAnualTotal = aprovadas.Sum(c => c.OrcamentoTotal),
                Campanhas = aprovadas,
                TotalPendentes = pendentes.Count,
                OrcamentoPendente = pendentes.Sum(c => c.OrcamentoTotal)
            };
        }

        // Ação da analista fica Pendente até a gestora validar; a da gestora já nasce Aprovada
        public async Task<AcaoEndomarketingResponse> CriarAsync(CriarAcaoEndomarketingRequest request, bool ehGestor, int usuarioId)
        {
            var publico = PublicosValidos.FirstOrDefault(p =>
                p.Equals(request.PublicoAlvo?.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("Público inválido. Use: Todos, Mulheres, Mães ou Pais.");

            var acao = new AcaoEndomarketing
            {
                Titulo = request.Titulo.Trim(),
                Descricao = request.Descricao.Trim(),
                Categoria = request.Categoria.Trim(),
                // Sem fuso: o PostgreSQL recusa data UTC (ex.: enviada pelo Swagger) nesta coluna
                DataAcao = DateTime.SpecifyKind(request.DataAcao, DateTimeKind.Unspecified),
                PublicoAlvo = publico,
                CustoPorPessoa = request.CustoPorPessoa,
                Status = ehGestor ? "Aprovada" : "Pendente",
                AnalistaId = ehGestor ? null : usuarioId,
                Ativa = true
            };

            await _endoRepo.AdicionarAsync(acao);

            var salva = await _endoRepo.ObterPorIdAsync(acao.Id) ?? acao;
            return Mapear(salva, await ContarPublicosAsync(ehGestor ? null : usuarioId));
        }

        public async Task<AcaoEndomarketingResponse> ValidarAsync(int id, bool aprovar)
        {
            var acao = await _endoRepo.ObterPorIdAsync(id)
                ?? throw new KeyNotFoundException("Ação de endomarketing não encontrada.");

            acao.Status = aprovar ? "Aprovada" : "Recusada";
            await _endoRepo.AtualizarAsync(acao);
            return Mapear(acao, await ContarPublicosAsync(null));
        }

        public async Task RemoverAsync(int id)
        {
            var acao = await _endoRepo.ObterPorIdAsync(id)
                ?? throw new KeyNotFoundException("Ação de endomarketing não encontrada.");

            await _endoRepo.RemoverAsync(acao);
        }

        // Quantos colaboradores ativos existem em cada público.
        // Analista: só a carteira dela (público e orçamento da equipe dela); gestora: a empresa toda.
        private async Task<Dictionary<string, int>> ContarPublicosAsync(int? analistaId)
        {
            var ativos = (await _funcRepo.ObterAtivosAsync())
                .Where(f => analistaId == null || f.AnalistaId == analistaId)
                .ToList();

            return new Dictionary<string, int>
            {
                ["Todos"] = ativos.Count,
                ["Mulheres"] = ativos.Count(f => f.Genero.Equals("Feminino", StringComparison.OrdinalIgnoreCase)),
                ["Mães"] = ativos.Count(f => f.EhMae),
                ["Pais"] = ativos.Count(f => f.EhPai)
            };
        }

        private static AcaoEndomarketingResponse Mapear(AcaoEndomarketing a, Dictionary<string, int> contagem)
        {
            var elegiveis = contagem.TryGetValue(a.PublicoAlvo, out var total) ? total : contagem["Todos"];
            var mes = a.DataAcao.ToString("MMMM", new CultureInfo("pt-BR"));

            return new AcaoEndomarketingResponse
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
    }
}

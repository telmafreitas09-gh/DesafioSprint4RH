using Sprint4RH.DTOs;
using Sprint4RH.Models;
using Sprint4RH.Repositories;

namespace Sprint4RH.Services
{
    public class EndomarketingService
    {
        private readonly IEndomarketingRepository _endoRepo;

        public EndomarketingService(IEndomarketingRepository endoRepo)
        {
            _endoRepo = endoRepo;
        }

        public async Task<AcaoEndomarketingResponse> CriarAcaoAsync(CriarAcaoEndomarketingRequest request)
        {
            var acao = new AcaoEndomarketing
            {
                Titulo = request.Titulo.Trim(),
                Descricao = request.Descricao.Trim(),
                Categoria = request.Categoria.Trim(),
                DataAcao = request.DataAcao,
                PublicoAlvo = string.IsNullOrWhiteSpace(request.PublicoAlvo) ? "Todos" : request.PublicoAlvo.Trim(),
                Ativa = true
            };

            await _endoRepo.AdicionarAsync(acao);
            return Mapear(acao);
        }

        public async Task<IEnumerable<AcaoEndomarketingResponse>> ListarPorPerfilAsync(string perfil)
        {
            var acoes = perfil.Equals("Gestor", StringComparison.OrdinalIgnoreCase)
                ? await _endoRepo.ObterTodasAsync()
                : await _endoRepo.ObterAtivasPorPerfilAsync(perfil);

            return acoes.Select(Mapear);
        }

        public async Task<AcaoEndomarketingResponse> ConfirmarParticipacaoAsync(int id)
        {
            var acao = await _endoRepo.ObterPorIdAsync(id)
                ?? throw new KeyNotFoundException("Ação de endomarketing não encontrada.");

            if (!acao.Ativa)
                throw new InvalidOperationException("Esta ação já foi encerrada.");

            acao.ParticipacoesConfirmadas += 1;
            await _endoRepo.AtualizarAsync(acao);
            return Mapear(acao);
        }

        public async Task EncerrarAcaoAsync(int id)
        {
            var acao = await _endoRepo.ObterPorIdAsync(id)
                ?? throw new KeyNotFoundException("Ação de endomarketing não encontrada.");

            acao.Ativa = false;
            await _endoRepo.AtualizarAsync(acao);
        }

        private static AcaoEndomarketingResponse Mapear(AcaoEndomarketing a) => new()
        {
            Id = a.Id,
            Titulo = a.Titulo,
            Descricao = a.Descricao,
            Categoria = a.Categoria,
            DataAcao = a.DataAcao,
            PublicoAlvo = a.PublicoAlvo,
            ParticipacoesConfirmadas = a.ParticipacoesConfirmadas,
            Ativa = a.Ativa
        };
    }
}
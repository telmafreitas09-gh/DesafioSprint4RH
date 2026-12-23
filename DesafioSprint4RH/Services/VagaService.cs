using Sprint4RH.DTOs;
using Sprint4RH.Models;
using Sprint4RH.Repositories;

namespace Sprint4RH.Services
{
    // Regras das vagas: a gestora abre e envia para uma analista; a analista contrata pela vaga
    public class VagaService
    {
        private readonly IVagaRepository _vagaRepo;
        private readonly IUsuarioRepository _usuarioRepo;

        public VagaService(IVagaRepository vagaRepo, IUsuarioRepository usuarioRepo)
        {
            _vagaRepo = vagaRepo;
            _usuarioRepo = usuarioRepo;
        }

        private static DateOnly Hoje => DateOnly.FromDateTime(DateTime.Today);

        // analistaId nulo = todas (gestora)
        public async Task<IEnumerable<VagaResponse>> ListarAsync(int? analistaId)
        {
            var vagas = await _vagaRepo.ObterAsync(analistaId);
            return vagas.Select(Mapear);
        }

        // Indicador dos cartões: vagas abertas e fechadas no mês e tempo médio de fechamento
        public async Task<IEnumerable<ResumoVagasAnalistaResponse>> ResumoPorAnalistaAsync(int? analistaId)
        {
            var analistas = await _usuarioRepo.ObterAnalistasAsync(analistaId);
            var vagas = (await _vagaRepo.ObterAsync(analistaId)).ToList();

            bool NoMes(DateOnly? data) => data.HasValue && data.Value.Year == Hoje.Year && data.Value.Month == Hoje.Month;

            return analistas.Select(a =>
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
            }).ToList();
        }

        // Só a gestora abre vagas e escolhe qual analista vai trabalhar nela
        public async Task<VagaResponse> CriarAsync(CriarVagaRequest request)
        {
            if (request.AnalistaId == null)
                throw new InvalidOperationException("Escolha a analista que vai trabalhar a vaga.");

            var analista = await _usuarioRepo.ObterAnalistaPorIdAsync(request.AnalistaId.Value)
                ?? throw new InvalidOperationException("Analista não encontrada.");

            if (request.DataAbertura > Hoje)
                throw new InvalidOperationException("A data de abertura não pode estar no futuro.");

            var vaga = new Vaga
            {
                Cargo = DadosValidacao.ExigirLetras(request.Cargo, "cargo"),
                Area = DadosValidacao.ExigirLetras(request.Area, "área"),
                Posicoes = request.Posicoes,
                DataAbertura = request.DataAbertura,
                Status = "Aberta",
                SalarioAcimaDoLimite = request.SalarioAcimaDoLimite,
                AnalistaId = analista.Id,
                Analista = analista
            };

            await _vagaRepo.AdicionarAsync(vaga);
            return Mapear(vaga);
        }

        // Encerra o saldo restante (vaga cancelada não entra no tempo médio)
        public async Task<VagaResponse> CancelarAsync(int id)
        {
            var vaga = await _vagaRepo.ObterPorIdAsync(id)
                ?? throw new KeyNotFoundException("Vaga não encontrada.");

            if (vaga.Status != "Aberta")
                throw new InvalidOperationException("Só é possível cancelar uma vaga aberta.");

            vaga.Status = "Cancelada";
            vaga.DataFechamento = null;
            await _vagaRepo.AtualizarAsync(vaga);
            return Mapear(vaga);
        }

        public async Task ExcluirAsync(int id)
        {
            var vaga = await _vagaRepo.ObterPorIdAsync(id)
                ?? throw new KeyNotFoundException("Vaga não encontrada.");

            await _vagaRepo.RemoverAsync(vaga);
        }

        private static VagaResponse Mapear(Vaga v) => new()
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
            DiasEmAberto = v.Status == "Aberta" ? Hoje.DayNumber - v.DataAbertura.DayNumber : 0,
            SalarioAcimaDoLimite = v.SalarioAcimaDoLimite,
            AnalistaId = v.AnalistaId,
            AnalistaNome = v.Analista?.Nome ?? string.Empty
        };
    }
}

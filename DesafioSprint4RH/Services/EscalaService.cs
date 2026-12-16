using Sprint4RH.DTOs;
using Sprint4RH.Models;
using Sprint4RH.Repositories;

namespace Sprint4RH.Services
{
    public class EscalaService
    {
        private readonly IEscalaRepository _escalaRepo;
        private readonly IFuncionarioRepository _funcRepo;
        private readonly BrasilApiService _brasilApi;
        private static readonly DateOnly DataCorte5x2 = new(2026, 12, 16);

        public EscalaService(
            IEscalaRepository escalaRepo,
            IFuncionarioRepository funcRepo,
            BrasilApiService brasilApi)
        {
            _escalaRepo = escalaRepo;
            _funcRepo = funcRepo;
            _brasilApi = brasilApi;
        }

        public async Task<EscalaResponse> CriarEscalaAsync(CriarEscalaRequest request)
        {
            var func = await _funcRepo.ObterPorIdAsync(request.FuncionarioId)
                ?? throw new KeyNotFoundException("Funcionário não encontrado.");

            if (!func.Ativo)
                throw new InvalidOperationException("Não é possível atribuir escala a um funcionário desligado.");

            // Regra de Negócio: A partir de 16/12/2026 apenas escala 5x2 é permitida
            if (request.DataInicioVigencia >= DataCorte5x2 &&
                !request.ModeloEscala.Trim().Equals("5x2", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Diretriz de RH: A partir de 16/12/2026, todas as escalas devem seguir obrigatoriamente o regime 5x2.");
            }

            if (await _escalaRepo.ExisteEscalaNaDataAsync(request.FuncionarioId, request.DataInicioVigencia))
                throw new InvalidOperationException("Já existe uma escala cadastrada para este funcionário nesta data de início.");

            var folgasValidas = new[] { "Sábado e Domingo", "Domingo e Segunda", "Sexta e Sábado" };
            if (!folgasValidas.Contains(request.DiasFolga.Trim(), StringComparer.OrdinalIgnoreCase))
                throw new InvalidOperationException("Na escala 5x2, as folgas devem ser: 'Sábado e Domingo', 'Domingo e Segunda' ou 'Sexta e Sábado'.");

            var feriados = await _brasilApi.ObterFeriadosNacionaisAsync(request.DataInicioVigencia.Year);
            var feriadoSemana = feriados.FirstOrDefault(f =>
                DateOnly.TryParse(f.Date, out var dtFeriado) &&
                Math.Abs(dtFeriado.DayNumber - request.DataInicioVigencia.DayNumber) <= 6);

            string obsFeriado = feriadoSemana != null
                ? $"Atenção: Feriado nacional ({feriadoSemana.Name} em {feriadoSemana.Date}) na semana de início (BrasilAPI)."
                : "Sem feriados nacionais na semana de início (BrasilAPI).";

            var escala = new EscalaTrabalho
            {
                FuncionarioId = func.Id,
                ModeloEscala = request.DataInicioVigencia >= DataCorte5x2 ? "5x2" : request.ModeloEscala.Trim(),
                DataInicioVigencia = request.DataInicioVigencia,
                DiasFolga = request.DiasFolga.Trim(),
                ObservacaoFeriado = obsFeriado
            };

            await _escalaRepo.AdicionarAsync(escala);

            return Mapear(escala, func.Nome, func.Area);
        }

        public async Task<IEnumerable<EscalaResponse>> ListarTodasAsync()
        {
            var escalas = await _escalaRepo.ObterTodasAsync();
            return escalas.Select(e => Mapear(e, e.Funcionario?.Nome ?? "", e.Funcionario?.Area ?? ""));
        }

        public async Task<IEnumerable<EscalaResponse>> ListarPorFuncionarioAsync(int funcionarioId)
        {
            var escalas = await _escalaRepo.ObterPorFuncionarioAsync(funcionarioId);
            return escalas.Select(e => Mapear(e, e.Funcionario?.Nome ?? "", e.Funcionario?.Area ?? ""));
        }

        private static EscalaResponse Mapear(EscalaTrabalho e, string nome, string area) => new()
        {
            Id = e.Id,
            FuncionarioId = e.FuncionarioId,
            FuncionarioNome = nome,
            Area = area,
            ModeloEscala = e.ModeloEscala,
            DataInicioVigencia = e.DataInicioVigencia,
            DiasFolga = e.DiasFolga,
            ObservacaoFeriado = e.ObservacaoFeriado
        };
    }
}
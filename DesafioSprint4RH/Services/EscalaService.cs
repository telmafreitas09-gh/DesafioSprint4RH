using Sprint4RH.DTOs;
using Sprint4RH.Models;
using Sprint4RH.Repositories;

namespace Sprint4RH.Services
{
    public class EscalaService
    {
        private readonly IEscalaRepository _escalaRepo;
        private readonly IFuncionarioRepository _funcRepo;
        private static readonly DateOnly DataCorte5x2 = new(2026, 12, 16);

        // Política 5x2: a empresa funciona de domingo a domingo e cada
        // colaborador trabalha 5 dias e folga 2 dias seguidos
        public static readonly string[] FolgasPermitidas =
        {
            "Domingo e Segunda",
            "Segunda e Terça",
            "Terça e Quarta",
            "Quarta e Quinta",
            "Quinta e Sexta",
            "Sexta e Sábado",
            "Sábado e Domingo"
        };

        public EscalaService(
            IEscalaRepository escalaRepo,
            IFuncionarioRepository funcRepo)
        {
            _escalaRepo = escalaRepo;
            _funcRepo = funcRepo;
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

            // Folga precisa ser um dos pares de dias seguidos permitidos
            var folga = FolgasPermitidas.FirstOrDefault(f =>
                f.Equals(request.DiasFolga.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException(
                    "Na escala 5x2 a folga deve ser de dois dias seguidos (ex.: 'Segunda e Terça').");

            var modelo = request.DataInicioVigencia >= DataCorte5x2 ? "5x2" : request.ModeloEscala.Trim();

            // Se já existe escala nessa data, apenas atualiza a folga
            var existente = await _escalaRepo.ObterPorFuncionarioEDataAsync(func.Id, request.DataInicioVigencia);
            if (existente != null)
            {
                existente.ModeloEscala = modelo;
                existente.DiasFolga = folga;
                await _escalaRepo.AtualizarAsync(existente);
                return Mapear(existente, func.Nome, func.Area);
            }

            var escala = new EscalaTrabalho
            {
                FuncionarioId = func.Id,
                ModeloEscala = modelo,
                DataInicioVigencia = request.DataInicioVigencia,
                DiasFolga = folga,
                ObservacaoFeriado = "Escala validada pelas diretrizes internas de RH."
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
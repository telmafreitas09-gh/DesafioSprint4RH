using Sprint4RH.DTOs;
using Sprint4RH.Models;
using Sprint4RH.Repositories;

namespace Sprint4RH.Services
{
    // Regras dos afastamentos: registro do atestado, data de liberação do retorno e lista de afastados
    public class AtestadoService
    {
        private static readonly string[] ExtensoesPermitidas = { ".jpg", ".jpeg", ".png", ".pdf" };
        private const long TamanhoMaximo = 10 * 1024 * 1024; // 10 MB
        private const int DiasParaExameRetorno = 15;

        private readonly IAtestadoRepository _atestadoRepo;
        private readonly IFuncionarioRepository _funcRepo;
        private readonly IWebHostEnvironment _env;

        public AtestadoService(IAtestadoRepository atestadoRepo, IFuncionarioRepository funcRepo, IWebHostEnvironment env)
        {
            _atestadoRepo = atestadoRepo;
            _funcRepo = funcRepo;
            _env = env;
        }

        private static DateOnly Hoje => DateOnly.FromDateTime(DateTime.Today);

        public async Task<AtestadoRegistradoResponse> RegistrarAsync(AtestadoUploadDto dto, bool ehGestor, int usuarioId)
        {
            var funcionario = await _funcRepo.ObterPorIdAsync(dto.FuncionarioId)
                ?? throw new KeyNotFoundException("Funcionário não encontrado.");

            if (!ehGestor && funcionario.AnalistaId != usuarioId)
                throw new UnauthorizedAccessException("Este colaborador não pertence à sua carteira.");

            if (await _atestadoRepo.ExisteAsync(funcionario.Id, dto.DataInicio, dto.DiasAfastamento))
                throw new InvalidOperationException("Este atestado já foi registrado para este colaborador.");

            var (nomeOriginal, caminho) = await SalvarArquivoAsync(dto.Arquivo);

            // O retorno é liberado no dia seguinte ao último dia de afastamento
            var atestado = new Atestado
            {
                FuncionarioId = funcionario.Id,
                DataInicio = dto.DataInicio,
                DiasAfastamento = dto.DiasAfastamento,
                DataRetorno = dto.DataInicio.AddDays(dto.DiasAfastamento),
                Cid = string.IsNullOrWhiteSpace(dto.Cid) ? null : dto.Cid.Trim().ToUpper(),
                Status = "Validado",
                ExigeExameRetorno = dto.DiasAfastamento >= DiasParaExameRetorno,
                NomeArquivo = nomeOriginal,
                CaminhoArquivo = caminho,
                DataRegistro = DateTime.Now
            };

            await _atestadoRepo.AdicionarAsync(atestado);

            return new AtestadoRegistradoResponse
            {
                Id = atestado.Id,
                DataInicio = atestado.DataInicio,
                DiasAfastamento = atestado.DiasAfastamento,
                DataRetorno = atestado.DataRetorno,
                ExigeExameRetorno = atestado.ExigeExameRetorno,
                Mensagem = atestado.ExigeExameRetorno
                    ? "Atestado registrado! Afastamento de 15 dias ou mais: o retorno exige exame médico."
                    : "Atestado registrado com sucesso!"
            };
        }

        // Quem está afastado, quem aguarda o exame de retorno e quem voltou nos últimos 7 dias
        public async Task<IEnumerable<AfastamentoResponse>> ListarAfastamentosAsync(int? analistaId)
        {
            var atestados = await _atestadoRepo.ObterParaListaDeAfastadosAsync(Hoje.AddDays(-7), analistaId);

            // Uma linha por colaborador: vale o afastamento que termina mais tarde
            return atestados
                .Where(a => a.DataInicio <= Hoje)
                .GroupBy(a => a.FuncionarioId)
                .Select(g => g.OrderByDescending(a => a.DataRetorno).First())
                .Select(a => new AfastamentoResponse
                {
                    Id = a.Id,
                    FuncionarioId = a.FuncionarioId,
                    Colaborador = a.Funcionario?.Nome ?? string.Empty,
                    Area = a.Funcionario?.Area ?? string.Empty,
                    AnalistaNome = a.Funcionario?.Analista?.Nome ?? string.Empty,
                    DataAfastamento = a.DataInicio,
                    DiasAfastamento = a.DiasAfastamento,
                    LiberacaoRetorno = a.DataRetorno,
                    DiasParaRetorno = Math.Max(a.DataRetorno.DayNumber - Hoje.DayNumber, 0),
                    ExigeExameRetorno = a.ExigeExameRetorno,
                    Cid = a.Cid ?? string.Empty,
                    RetornoLiberadoEm = a.RetornoLiberadoEm,
                    Situacao = DefinirSituacao(a)
                })
                .OrderBy(a => a.Situacao == "Retorno liberado" ? 1 : 0)
                .ThenBy(a => a.LiberacaoRetorno)
                .ToList();
        }

        // Afastado até a data de retorno; com 15 dias ou mais, só volta depois que a gestora libera
        private static string DefinirSituacao(Atestado a)
        {
            if (a.DataRetorno > Hoje) return "Afastado";
            if (a.ExigeExameRetorno && a.RetornoLiberadoEm == null) return "Aguardando exame de retorno";
            return "Retorno liberado";
        }

        // A gestora confirma o exame de retorno e libera o colaborador para voltar
        public async Task LiberarRetornoAsync(int atestadoId)
        {
            var atestado = await _atestadoRepo.ObterPorIdAsync(atestadoId)
                ?? throw new KeyNotFoundException("Atestado não encontrado.");

            if (!atestado.ExigeExameRetorno)
                throw new InvalidOperationException("Este afastamento não exige exame: o retorno é liberado automaticamente.");

            if (atestado.RetornoLiberadoEm != null)
                throw new InvalidOperationException("O retorno deste colaborador já foi liberado.");

            if (atestado.DataRetorno > Hoje)
                throw new InvalidOperationException($"O afastamento termina em {atestado.DataRetorno:dd/MM/yyyy}. Libere o retorno a partir dessa data.");

            atestado.RetornoLiberadoEm = Hoje;
            await _atestadoRepo.AtualizarAsync(atestado);
        }

        // Totais de afastamento: a analista vê os da carteira dela; a gestora, os da empresa toda
        public async Task<ResumoAtestadosResponse> ResumoAsync(int? analistaId)
        {
            var lista = (await _atestadoRepo.ObterValidosAsync(analistaId)).ToList();

            return new ResumoAtestadosResponse
            {
                TotalAtestados = lista.Count,
                // Conta pessoas, não atestados (a mesma pessoa pode ter mais de um atestado)
                AfastadosHoje = lista.Where(a => a.DataInicio <= Hoje && a.DataRetorno > Hoje)
                    .Select(a => a.FuncionarioId).Distinct().Count(),
                TotalDiasAfastamento = lista.Sum(a => a.DiasAfastamento),
                PorArea = lista
                    .GroupBy(a => a.Funcionario?.Area ?? "Não informada")
                    .Select(g => new ResumoAtestadosPorArea
                    {
                        Area = g.Key,
                        QuantidadeAtestados = g.Count(),
                        TotalDiasAfastamento = g.Sum(x => x.DiasAfastamento)
                    })
                    .OrderByDescending(x => x.TotalDiasAfastamento)
                    .ToList()
            };
        }

        // Guarda o arquivo do atestado (foto JPG/PNG ou PDF, até 10 MB) na pasta Uploads
        private async Task<(string? nome, string? caminho)> SalvarArquivoAsync(IFormFile? arquivo)
        {
            if (arquivo == null || arquivo.Length == 0)
                return (null, null);

            var extensao = Path.GetExtension(arquivo.FileName).ToLowerInvariant();
            if (!ExtensoesPermitidas.Contains(extensao))
                throw new InvalidOperationException("Envie o atestado em JPG, PNG ou PDF.");

            if (arquivo.Length > TamanhoMaximo)
                throw new InvalidOperationException("O arquivo do atestado deve ter no máximo 10 MB.");

            var pasta = Path.Combine(_env.ContentRootPath, "Uploads", "Atestados");
            Directory.CreateDirectory(pasta);

            var nomeOriginal = Path.GetFileName(arquivo.FileName);
            var nomeUnico = $"{Guid.NewGuid():N}{extensao}";

            await using var stream = new FileStream(Path.Combine(pasta, nomeUnico), FileMode.Create);
            await arquivo.CopyToAsync(stream);

            return (nomeOriginal, Path.Combine("Uploads", "Atestados", nomeUnico));
        }
    }
}

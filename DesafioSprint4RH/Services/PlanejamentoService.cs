using System.Text.Json;
using ClosedXML.Excel;
using DesafioSprint4RH.DTOs;
using DesafioSprint4RH.Entities;
using DesafioSprint4RH.Repositories;

namespace DesafioSprint4RH.Services;

public class PlanejamentoService : IPlanejamentoService
{
    private readonly IPlanejamentoRepository _repository;
    private readonly HttpClient _httpClient;

    public PlanejamentoService(IPlanejamentoRepository repository, HttpClient httpClient)
    {
        _repository = repository;
        _httpClient = httpClient;
    }

    public async Task<int> SincronizarColaboradoresExternosAsync(int usuarioId, int quantidade = 50)
    {
        if (quantidade <= 0 || quantidade > 500)
            throw new ArgumentException("A quantidade deve estar entre 1 e 500 colaboradores.");

        var response = await _httpClient.GetStringAsync($"https://randomuser.me/api/?results={quantidade}&nat=br");
        using var doc = JsonDocument.Parse(response);
        var results = doc.RootElement.GetProperty("results");

        var setores = new[] { "Tecnologia", "Comercial", "Operações", "Financeiro", "Marketing" };
        var random = new Random();
        var novosColaboradores = new List<Colaborador>();

        foreach (var item in results.EnumerateArray())
        {
            var nomeObj = item.GetProperty("name");
            var nomeCompleto = $"{nomeObj.GetProperty("first").GetString()} {nomeObj.GetProperty("last").GetString()}";
            var generoApi = item.GetProperty("gender").GetString();
            var dataNasc = item.GetProperty("dob").GetProperty("date").GetDateTime();

            novosColaboradores.Add(new Colaborador
            {
                Nome = nomeCompleto,
                Genero = generoApi == "female" ? "Feminino" : "Masculino",
                Setor = setores[random.Next(setores.Length)],
                DataNascimento = dataNasc,
                UsuarioId = usuarioId
            });
        }

        await _repository.AdicionarColaboradoresAsync(novosColaboradores);
        return novosColaboradores.Count;
    }

    public async Task<int> ImportarColaboradoresExcelAsync(int usuarioId, Stream arquivoExcel)
    {
        if (arquivoExcel == null || arquivoExcel.Length == 0)
            throw new ArgumentException("Selecione uma planilha Excel (.xlsx) válida.");

        using var workbook = new XLWorkbook(arquivoExcel);
        var planilha = workbook.Worksheet(1);
        var linhas = planilha.RangeUsed()?.RowsUsed().Skip(1);

        if (linhas == null) return 0;

        var novosColaboradores = new List<Colaborador>();

        foreach (var linha in linhas)
        {
            var nome = linha.Cell(1).GetString().Trim();
            if (string.IsNullOrWhiteSpace(nome)) continue;

            var generoRaw = linha.Cell(2).GetString().Trim().ToLower();
            var genero = (generoRaw.StartsWith("f") || generoRaw == "mulher") ? "Feminino" : "Masculino";

            var setor = linha.Cell(3).GetString().Trim();
            if (string.IsNullOrWhiteSpace(setor)) setor = "Geral";

            DateTime dataNasc = DateTime.TryParse(linha.Cell(4).GetString(), out var dt)
                ? dt
                : new DateTime(1995, 1, 1);

            novosColaboradores.Add(new Colaborador
            {
                Nome = nome,
                Genero = genero,
                Setor = setor,
                DataNascimento = dataNasc,
                UsuarioId = usuarioId
            });
        }

        if (novosColaboradores.Count > 0)
            await _repository.AdicionarColaboradoresAsync(novosColaboradores);

        return novosColaboradores.Count;
    }

    public async Task<int> LimparBaseColaboradoresAsync(int usuarioId)
    {
        var lista = await _repository.ListarColaboradoresPorUsuarioAsync(usuarioId);
        if (lista.Count == 0) return 0;

        await _repository.RemoverTodosColaboradoresUsuarioAsync(usuarioId);
        return lista.Count;
    }

    public async Task<IndicadorMeta> CalcularSugestaoMetaAsync(int usuarioId, string nomeIndicador, bool menorEMelhor, List<decimal> valoresMensais)
    {
        if (string.IsNullOrWhiteSpace(nomeIndicador))
            throw new ArgumentException("O nome do indicador é obrigatório.");

        if (valoresMensais == null || valoresMensais.Count == 0)
            throw new ArgumentException("Informe ao menos um valor mensal histórico.");

        var media = Math.Round(valoresMensais.Average(), 2);
        var melhorMes = menorEMelhor ? valoresMensais.Min() : valoresMensais.Max();

        decimal conservadora, realista, desafiadora;

        if (menorEMelhor)
        {
            conservadora = Math.Round(media * 0.95m, 2);
            realista = Math.Round((media + melhorMes) / 2m, 2);
            desafiadora = Math.Round(melhorMes * 0.90m, 2);
        }
        else
        {
            conservadora = Math.Round(media * 1.05m, 2);
            realista = Math.Round((media + melhorMes) / 2m, 2);
            desafiadora = Math.Round(melhorMes * 1.10m, 2);
        }

        var meta = new IndicadorMeta
        {
            NomeIndicador = nomeIndicador.Trim(),
            MenorEMelhor = menorEMelhor,
            MediaAnoAnterior = media,
            MelhorMesAnoAnterior = melhorMes,
            MetaConservadora = conservadora,
            MetaRealistaSebrae = realista,
            MetaDesafiadora = desafiadora,
            UsuarioId = usuarioId
        };

        await _repository.AdicionarIndicadorAsync(meta);
        return meta;
    }

    public async Task<bool> ExcluirIndicadorAsync(int usuarioId, bool isAdmin, int indicadorId)
    {
        var indicador = await _repository.ObterIndicadorPorIdAsync(indicadorId);
        if (indicador == null) return false;

        if (!isAdmin && indicador.UsuarioId != usuarioId)
            throw new UnauthorizedAccessException("Você não tem permissão para excluir este indicador.");

        await _repository.RemoverIndicadorAsync(indicador);
        return true;
    }

    public async Task<List<EventoCalendarizado>> GerarOrcamentoEventosAsync(int usuarioId, decimal reajustePercentual)
    {
        if (reajustePercentual < 0)
            throw new ArgumentException("O percentual de reajuste não pode ser negativo.");

        var colaboradores = await _repository.ListarColaboradoresPorUsuarioAsync(usuarioId);
        int totalGeral = colaboradores.Count;
        int totalMulheres = colaboradores.Count(c => c.Genero == "Feminino");
        int totalHomens = colaboradores.Count(c => c.Genero == "Masculino");

        var catalogoEventos = new List<(string Nome, int Mes, string Publico, decimal CustoBase)>
        {
            ("Dia Internacional da Mulher", 3, "Feminino", 65.00m),
            ("Dia das Mães", 5, "Feminino", 80.00m),
            ("Dia dos Pais", 8, "Masculino", 80.00m),
            ("Outubro Rosa & Novembro Azul", 10, "Todos", 45.00m),
            ("Confraternização de Fim de Ano", 12, "Todos", 180.00m)
        };

        var fatorReajuste = 1 + (reajustePercentual / 100m);
        var eventosGerados = new List<EventoCalendarizado>();

        foreach (var ev in catalogoEventos)
        {
            int qtdPublico = ev.Publico switch
            {
                "Feminino" => totalMulheres,
                "Masculino" => totalHomens,
                _ => totalGeral
            };

            var orcamento = Math.Round(qtdPublico * ev.CustoBase * fatorReajuste, 2);

            eventosGerados.Add(new EventoCalendarizado
            {
                NomeEvento = ev.Nome,
                Mes = ev.Mes,
                PublicoAlvo = ev.Publico,
                CustoPerCapitaAnterior = ev.CustoBase,
                PercentualReajuste = reajustePercentual,
                QtdPublicoCalculada = qtdPublico,
                OrcamentoTotalPrevisto = orcamento,
                UsuarioId = usuarioId
            });
        }

        await _repository.SubstituirEventosUsuarioAsync(usuarioId, eventosGerados);
        return eventosGerados;
    }

    public async Task<ResumoAnualDto> ObterResumoAnualAsync(int usuarioId)
    {
        var metas = await _repository.ListarIndicadoresPorUsuarioAsync(usuarioId);
        var eventos = await _repository.ListarEventosPorUsuarioAsync(usuarioId);
        var totalEventos = eventos.Sum(e => e.OrcamentoTotalPrevisto);

        return new ResumoAnualDto(metas, eventos, totalEventos);
    }

    public async Task<ConsolidadoGestorDto> ObterConsolidadoGestorAsync()
    {
        var usuarios = await _repository.ListarTodosUsuariosAsync();
        var mapaUsuarios = usuarios.ToDictionary(u => u.Id, u => u.Nome);

        var colaboradores = await _repository.ListarTodosColaboradoresAsync();
        var todasMetas = await _repository.ListarTodosIndicadoresAsync();
        var todosEventos = await _repository.ListarTodosEventosAsync();

        var metasDto = todasMetas.Select(m => new MetaConsolidadaDto(
            m.Id,
            mapaUsuarios.GetValueOrDefault(m.UsuarioId, "Analista"),
            m.NomeIndicador,
            m.MediaAnoAnterior,
            m.MetaConservadora,
            m.MetaRealistaSebrae,
            m.MetaDesafiadora,
            m.MetaAprovada
        )).ToList();

        var eventosDto = todosEventos.Select(e => new EventoConsolidadoDto(
            e.Id,
            mapaUsuarios.GetValueOrDefault(e.UsuarioId, "Analista"),
            e.NomeEvento,
            e.Mes,
            e.PublicoAlvo,
            e.QtdPublicoCalculada,
            e.OrcamentoTotalPrevisto
        )).ToList();

        var totalAnalistas = usuarios.Count(u => u.Perfil == "Analista");
        var orcamentoGlobal = eventosDto.Sum(e => e.OrcamentoTotalPrevisto);

        return new ConsolidadoGestorDto(
            totalAnalistas,
            colaboradores.Count,
            orcamentoGlobal,
            metasDto,
            eventosDto
        );
    }

    public async Task<bool> AprovarMetaAsync(int indicadorId, decimal valorAprovado)
    {
        var indicador = await _repository.ObterIndicadorPorIdAsync(indicadorId);
        if (indicador == null) return false;

        indicador.MetaAprovada = valorAprovado;
        await _repository.AtualizarIndicadorAsync(indicador);
        return true;
    }
}
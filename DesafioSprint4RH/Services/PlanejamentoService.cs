using System.Text.Json;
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

    public async Task<IndicadorMeta> CalcularSugestaoMetaAsync(int usuarioId, string nomeIndicador, bool menorEMelhor, List<decimal> valoresMensais)
    {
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
            NomeIndicador = nomeIndicador,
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

    public async Task<List<EventoCalendarizado>> GerarOrcamentoEventosAsync(int usuarioId, decimal reajustePercentual)
    {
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
}
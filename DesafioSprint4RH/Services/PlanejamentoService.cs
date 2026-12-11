using System.Text.Json;
using DesafioSprint4RH.Data;
using DesafioSprint4RH.Entities;
using Microsoft.EntityFrameworkCore;

namespace DesafioSprint4RH.Services;

public class PlanejamentoService
{
    private readonly AppDbContext _context;
    private readonly HttpClient _httpClient;

    public PlanejamentoService(AppDbContext context, HttpClient httpClient)
    {
        _context = context;
        _httpClient = httpClient;
    }

    // Consome a API externa RandomUser e grava os colaboradores no MySQL
    public async Task<int> SincronizarColaboradoresExternosAsync(int usuarioId, int quantidade = 50)
    {
        var response = await _httpClient.GetStringAsync($"https://randomuser.me/api/?results={quantidade}&nat=br");
        using var doc = JsonDocument.Parse(response);
        var results = doc.RootElement.GetProperty("results");

        var setores = new[] { "Operações", "Comercial", "Tecnologia", "Administrativo", "Logística" };
        var random = new Random();
        var lista = new List<Colaborador>();

        foreach (var item in results.EnumerateArray())
        {
            var nome = $"{item.GetProperty("name").GetProperty("first").GetString()} {item.GetProperty("name").GetProperty("last").GetString()}";
            var generoApi = item.GetProperty("gender").GetString();
            var dataNasc = item.GetProperty("dob").GetProperty("date").GetDateTime();

            lista.Add(new Colaborador
            {
                Nome = nome,
                Genero = generoApi == "female" ? "Feminino" : "Masculino",
                Setor = setores[random.Next(setores.Length)],
                DataNascimento = dataNasc,
                UsuarioId = usuarioId
            });
        }

        _context.Colaboradores.AddRange(lista);
        await _context.SaveChangesAsync();
        return lista.Count;
    }

    // Calcula as 3 metas (Conservadora, Realista Sebrae e Desafiadora)
    public async Task<IndicadorMeta> CalcularSugestaoMetaAsync(int usuarioId, string nomeIndicador, bool menorEMelhor, List<decimal> valoresMensais)
    {
        decimal media = Math.Round(valoresMensais.Average(), 2);
        decimal melhorMes = menorEMelhor ? valoresMensais.Min() : valoresMensais.Max();
        decimal realistaSebrae = Math.Round((media + melhorMes) / 2, 2);

        var indicador = new IndicadorMeta
        {
            NomeIndicador = nomeIndicador,
            MenorEMelhor = menorEMelhor,
            MediaAnoAnterior = media,
            MelhorMesAnoAnterior = melhorMes,
            MetaConservadora = media,
            MetaRealistaSebrae = realistaSebrae,
            MetaDesafiadora = melhorMes,
            UsuarioId = usuarioId
        };

        _context.IndicadoresMetas.Add(indicador);
        await _context.SaveChangesAsync();
        return indicador;
    }

    // Cruza colaboradores com os 5 eventos e aplica reajuste
    public async Task<List<EventoCalendarizado>> GerarOrcamentoEventosAsync(int usuarioId, decimal reajustePercentual)
    {
        var colaboradores = await _context.Colaboradores.Where(c => c.UsuarioId == usuarioId).ToListAsync();
        int totalGeral = colaboradores.Count;
        int totalMulheres = colaboradores.Count(c => c.Genero == "Feminino");
        int totalHomens = colaboradores.Count(c => c.Genero == "Masculino");

        var eventosBase = new List<(string Nome, int Mes, string Publico, int Qtd, decimal CustoBase)>
        {
            ("Dia das Mulheres", 3, "Feminino", totalMulheres, 45.00m),
            ("Dia das Mães", 5, "Feminino", totalMulheres, 80.00m),
            ("São João", 6, "Todos", totalGeral, 65.00m),
            ("Dia dos Pais", 8, "Masculino", totalHomens, 80.00m),
            ("Confraternização de Fim de Ano", 12, "Todos", totalGeral, 150.00m)
        };

        var resultados = new List<EventoCalendarizado>();

        foreach (var ev in eventosBase)
        {
            decimal custoReajustado = ev.CustoBase * (1 + (reajustePercentual / 100m));
            decimal totalEvento = Math.Round(ev.Qtd * custoReajustado, 2);

            resultados.Add(new EventoCalendarizado
            {
                NomeEvento = ev.Nome,
                Mes = ev.Mes,
                PublicoAlvo = ev.Publico,
                CustoPerCapitaAnterior = ev.CustoBase,
                PercentualReajuste = reajustePercentual,
                QtdPublicoCalculada = ev.Qtd,
                OrcamentoTotalPrevisto = totalEvento,
                UsuarioId = usuarioId
            });
        }

        _context.EventosCalendarizados.AddRange(resultados);
        await _context.SaveChangesAsync();
        return resultados;
    }
}
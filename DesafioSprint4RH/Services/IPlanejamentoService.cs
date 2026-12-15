using DesafioSprint4RH.DTOs;
using DesafioSprint4RH.Entities;

namespace DesafioSprint4RH.Services;

public interface IPlanejamentoService
{
    Task<int> SincronizarColaboradoresExternosAsync(int usuarioId, int quantidade = 50);
    Task<int> ImportarColaboradoresExcelAsync(int usuarioId, Stream arquivoExcel);
    Task<int> LimparBaseColaboradoresAsync(int usuarioId);

    Task<IndicadorMeta> CalcularSugestaoMetaAsync(int usuarioId, string nomeIndicador, bool menorEMelhor, List<decimal> valoresMensais);
    Task<bool> ExcluirIndicadorAsync(int usuarioId, bool isAdmin, int indicadorId);

    Task<List<EventoCalendarizado>> GerarOrcamentoEventosAsync(int usuarioId, decimal reajustePercentual);
    Task<ResumoAnualDto> ObterResumoAnualAsync(int usuarioId);

    Task<ConsolidadoGestorDto> ObterConsolidadoGestorAsync();
    Task<bool> AprovarMetaAsync(int indicadorId, decimal valorAprovado);
}
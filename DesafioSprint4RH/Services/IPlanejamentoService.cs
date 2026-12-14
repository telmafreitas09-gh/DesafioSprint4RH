using DesafioSprint4RH.DTOs;
using DesafioSprint4RH.Entities;

namespace DesafioSprint4RH.Services;

public interface IPlanejamentoService
{
    Task<int> SincronizarColaboradoresExternosAsync(int usuarioId, int quantidade = 50);
    Task<IndicadorMeta> CalcularSugestaoMetaAsync(int usuarioId, string nomeIndicador, bool menorEMelhor, List<decimal> valoresMensais);
    Task<List<EventoCalendarizado>> GerarOrcamentoEventosAsync(int usuarioId, decimal reajustePercentual);
    Task<ResumoAnualDto> ObterResumoAnualAsync(int usuarioId);
}
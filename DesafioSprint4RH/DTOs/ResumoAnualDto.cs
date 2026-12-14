using DesafioSprint4RH.Entities;

namespace DesafioSprint4RH.DTOs;

public record ResumoAnualDto(
    List<IndicadorMeta> Metas,
    List<EventoCalendarizado> Eventos,
    decimal OrcamentoTotalEventos
);
using DesafioSprint4RH.Entities;

namespace DesafioSprint4RH.DTOs;

public record ResumoAnualDto(
    List<IndicadorMeta> Metas,
    List<EventoCalendarizado> Eventos,
    decimal OrcamentoTotalEventos
);

public record MetaConsolidadaDto(
    int Id,
    string NomeAnalista,
    string NomeIndicador,
    decimal MediaAnoAnterior,
    decimal MetaConservadora,
    decimal MetaRealistaSebrae,
    decimal MetaDesafiadora,
    decimal? MetaAprovada
);

public record EventoConsolidadoDto(
    int Id,
    string NomeAnalista,
    string NomeEvento,
    int Mes,
    string PublicoAlvo,
    int QtdPublicoCalculada,
    decimal OrcamentoTotalPrevisto
);

public record ConsolidadoGestorDto(
    int TotalAnalistas,
    int TotalColaboradoresBase,
    decimal OrcamentoGlobalConsolidado,
    List<MetaConsolidadaDto> MetasTodasAnalistas,
    List<EventoConsolidadoDto> EventosTodasAnalistas
);

public record AprovarMetaRequest(decimal ValorAprovado);
namespace DesafioSprint4RH.DTOs;

public record CalculoMetaRequest(
    string NomeIndicador,
    bool MenorEMelhor,
    List<decimal> ValoresMensais
);
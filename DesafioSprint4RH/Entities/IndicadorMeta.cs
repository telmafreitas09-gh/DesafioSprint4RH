namespace DesafioSprint4RH.Entities;

public class IndicadorMeta
{
    public int Id { get; set; }
    public string NomeIndicador { get; set; } = string.Empty;
    public bool MenorEMelhor { get; set; }
    public decimal MediaAnoAnterior { get; set; }
    public decimal MelhorMesAnoAnterior { get; set; }
    public decimal MetaConservadora { get; set; }
    public decimal MetaRealistaSebrae { get; set; }
    public decimal MetaDesafiadora { get; set; }
    public decimal? MetaAprovada { get; set; }
    public int UsuarioId { get; set; }
}
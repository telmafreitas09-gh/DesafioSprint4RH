namespace DesafioSprint4RH.Entities;

public class EventoCalendarizado
{
    public int Id { get; set; }
    public string NomeEvento { get; set; } = string.Empty;
    public int Mes { get; set; }
    public string PublicoAlvo { get; set; } = string.Empty;
    public decimal CustoPerCapitaAnterior { get; set; }
    public decimal PercentualReajuste { get; set; }
    public int QtdPublicoCalculada { get; set; }
    public decimal OrcamentoTotalPrevisto { get; set; }
    public int UsuarioId { get; set; }
}

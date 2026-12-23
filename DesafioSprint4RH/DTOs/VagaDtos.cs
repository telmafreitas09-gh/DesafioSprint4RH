using System.ComponentModel.DataAnnotations;

namespace Sprint4RH.DTOs
{
    public class CriarVagaRequest
    {
        [Required(ErrorMessage = "Informe o cargo da vaga.")]
        [MaxLength(80)]
        public string Cargo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe a área da vaga.")]
        [MaxLength(80)]
        public string Area { get; set; } = string.Empty;

        [Range(1, 100, ErrorMessage = "A quantidade de posições deve ser entre 1 e 100.")]
        public int Posicoes { get; set; } = 1;

        [Required]
        public DateOnly DataAbertura { get; set; }

        // Só a gestora informa: escolhe a analista responsável pela vaga
        public int? AnalistaId { get; set; }

        // Salário acima de R$ 10.000: a contratação é feita pela gestora
        public bool SalarioAcimaDoLimite { get; set; }
    }

    public class VagaResponse
    {
        public int Id { get; set; }
        public string Cargo { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public int Posicoes { get; set; }
        public int PosicoesPreenchidas { get; set; }
        public int Saldo { get; set; }
        public DateOnly DataAbertura { get; set; }
        public DateOnly? DataFechamento { get; set; }
        public string Status { get; set; } = string.Empty;
        public int? DiasParaFechar { get; set; }
        public int DiasEmAberto { get; set; }
        public bool SalarioAcimaDoLimite { get; set; }
        public int AnalistaId { get; set; }
        public string AnalistaNome { get; set; } = string.Empty;
    }

    // Indicador por analista: vagas do mês e tempo médio de fechamento
    public class ResumoVagasAnalistaResponse
    {
        public int AnalistaId { get; set; }
        public string AnalistaNome { get; set; } = string.Empty;
        public string AnalistaEmail { get; set; } = string.Empty;
        public int AbertasNoMes { get; set; }
        public int FechadasNoMes { get; set; }
        public int EmAberto { get; set; }
        public double? TempoMedioFechamento { get; set; }
    }
}

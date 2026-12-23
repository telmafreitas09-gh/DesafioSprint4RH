using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sprint4RH.Models
{
    // Vaga de emprego aberta por uma analista (base do indicador vagas x tempo de fechamento)
    public class Vaga
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(80)]
        public string Cargo { get; set; } = string.Empty;

        [Required, MaxLength(80)]
        public string Area { get; set; } = string.Empty;

        public int Posicoes { get; set; } = 1;

        // Quantas posições já foram preenchidas com colaboradores cadastrados
        public int PosicoesPreenchidas { get; set; }

        [NotMapped]
        public int Saldo => Math.Max(Posicoes - PosicoesPreenchidas, 0);

        [Required]
        public DateOnly DataAbertura { get; set; }

        public DateOnly? DataFechamento { get; set; }

        // Aberta, Fechada ou Cancelada
        [Required, MaxLength(20)]
        public string Status { get; set; } = "Aberta";

        // Salário acima de R$ 10.000: a gestora contrata; até esse valor, a analista contrata
        public bool SalarioAcimaDoLimite { get; set; }

        [Required]
        public int AnalistaId { get; set; }

        [ForeignKey(nameof(AnalistaId))]
        public Usuario? Analista { get; set; }

        // Regra da contratação: preenche uma posição e fecha a vaga quando o saldo zera
        public void PreencherUmaPosicao(DateOnly hoje)
        {
            if (Status != "Aberta" || Saldo == 0)
                throw new InvalidOperationException("Esta vaga não tem mais posições em aberto.");

            PosicoesPreenchidas++;
            if (Saldo == 0)
            {
                Status = "Fechada";
                DataFechamento = hoje;
            }
        }

        // Quantos dias a vaga levou para ser fechada
        [NotMapped]
        public int? DiasParaFechar => DataFechamento.HasValue
            ? DataFechamento.Value.DayNumber - DataAbertura.DayNumber
            : null;
    }
}

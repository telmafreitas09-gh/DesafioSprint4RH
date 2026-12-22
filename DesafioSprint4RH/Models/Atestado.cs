using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sprint4RH.Models
{
    public class Atestado
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int FuncionarioId { get; set; }

        [ForeignKey(nameof(FuncionarioId))]
        public Funcionario? Funcionario { get; set; }

        [Required]
        public DateOnly DataInicio { get; set; }

        [Required]
        public int DiasAfastamento { get; set; }

        // Calculado automaticamente: DataInicio + DiasAfastamento
        public DateOnly DataRetorno { get; set; }

        [StringLength(15)]
        public string? Cid { get; set; }

        // "Recebido", "Validado", "Recusado"
        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Validado";

        // Exige exame de retorno ao trabalho (ex.: >= 30 dias pela NR-7 ou regra interna de alerta >= 15 dias)
        public bool ExigeExameRetorno { get; set; }

        // Preenchido quando a gestora libera o retorno após o exame
        public DateOnly? RetornoLiberadoEm { get; set; }

        [StringLength(255)]
        public string? NomeArquivo { get; set; }

        [StringLength(300)]
        public string? CaminhoArquivo { get; set; }

        public DateTime DataRegistro { get; set; } = DateTime.Now;
    }
}
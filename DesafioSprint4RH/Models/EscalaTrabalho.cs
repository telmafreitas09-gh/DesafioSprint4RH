using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Sprint4RH.Models
{
    public class EscalaTrabalho
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int FuncionarioId { get; set; }

        [ForeignKey("FuncionarioId")]
        [JsonIgnore]
        public Funcionario? Funcionario { get; set; }

        [Required, MaxLength(10)]
        public string ModeloEscala { get; set; } = "5x2";

        [Required]
        public DateOnly DataInicioVigencia { get; set; }

        [Required, MaxLength(40)]
        public string DiasFolga { get; set; } = "Sábado e Domingo";

        [MaxLength(250)]
        public string ObservacaoFeriado { get; set; } = string.Empty;
    }
}
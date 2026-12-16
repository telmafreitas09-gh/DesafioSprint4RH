using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Sprint4RH.Models
{
    public class Funcionario
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Nome { get; set; } = string.Empty;

        [Required, MaxLength(14)]
        public string Cpf { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Telefone { get; set; } = string.Empty;

        [MaxLength(15)]
        public string Genero { get; set; } = string.Empty;

        [Required, MaxLength(60)]
        public string Cargo { get; set; } = string.Empty;

        [Required, MaxLength(60)]
        public string Area { get; set; } = string.Empty; // TI, RH, Financeiro, Comercial, Operações

        [Required, MaxLength(20)]
        public string TipoContrato { get; set; } = "CLT"; // CLT, PJ, Estágio

        [Column(TypeName = "decimal(12,2)")]
        public decimal SalarioBase { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal ValeTransporte { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal ValeRefeicao { get; set; }

        [Required]
        public DateOnly DataContratacao { get; set; }

        public bool Ativo { get; set; } = true;

        // Endereço preenchido automaticamente via API Externa (BrasilAPI CEP)
        [MaxLength(9)]
        public string Cep { get; set; } = string.Empty;

        [MaxLength(120)]
        public string Logradouro { get; set; } = string.Empty;

        [MaxLength(60)]
        public string Cidade { get; set; } = string.Empty;

        [MaxLength(2)]
        public string Uf { get; set; } = string.Empty;

        // Nota de desempenho (1 a 5)
        public double NotaDesempenho { get; set; } = 5.0;

        [JsonIgnore]
        public ICollection<EscalaTrabalho> Escalas { get; set; } = new List<EscalaTrabalho>();
    }
}
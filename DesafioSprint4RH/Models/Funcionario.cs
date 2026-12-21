using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sprint4RH.Models
{
    public class Funcionario
    {
        [Key]
        public int Id { get; set; }

        [StringLength(20)]
        public string Matricula { get; set; } = string.Empty;

        [Required]
        [StringLength(120)]
        public string Nome { get; set; } = string.Empty;

        [StringLength(20)]
        public string Cpf { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(120)]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        public string Telefone { get; set; } = string.Empty;

        [Required]
        [StringLength(80)]
        public string Cargo { get; set; } = string.Empty;

        [Required]
        [StringLength(80)]
        public string Area { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string TipoContrato { get; set; } = "CLT";

        // Escala trabalhista (fixada em 5x2 para o escopo atual)
        [Required]
        [StringLength(10)]
        public string Escala { get; set; } = "5x2";

        // Campos usados para filtros de Endomarketing e Orçamento Anual
        [Required]
        [StringLength(30)]
        public string Genero { get; set; } = "Não informado"; // "Feminino", "Masculino", "Outro"

        public bool EhMae { get; set; } = false;

        public bool EhPai { get; set; } = false;

        // Campos financeiros originais do DbInitializer
        [Column(TypeName = "decimal(10,2)")]
        public decimal SalarioBase { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal ValeTransporte { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal ValeRefeicao { get; set; }

        [NotMapped]
        public decimal CustoTotalMensal => SalarioBase + ValeTransporte + ValeRefeicao;

        public DateOnly DataContratacao { get; set; } = DateOnly.FromDateTime(DateTime.Now);

        // Endereço
        [StringLength(15)]
        public string Cep { get; set; } = string.Empty;

        [StringLength(150)]
        public string Logradouro { get; set; } = string.Empty;

        [StringLength(80)]
        public string Cidade { get; set; } = string.Empty;

        [StringLength(2)]
        public string Uf { get; set; } = string.Empty;

        // Mantido como double para compatibilidade com os valores do DbInitializer
        public double NotaDesempenho { get; set; }

        public bool Ativo { get; set; } = true;

        // Analista responsável pela carteira deste colaborador
        public int? AnalistaId { get; set; }

        [ForeignKey(nameof(AnalistaId))]
        public Usuario? Analista { get; set; }

        // Vaga que este colaborador preencheu (vazio = cadastrado sem vaga)
        public int? VagaId { get; set; }

        [ForeignKey(nameof(VagaId))]
        public Vaga? Vaga { get; set; }
    }
}
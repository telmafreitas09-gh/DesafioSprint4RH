using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sprint4RH.Models
{
    public class AcaoEndomarketing
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(120)]
        public string Titulo { get; set; } = string.Empty;

        [Required, MaxLength(500)]
        public string Descricao { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string Categoria { get; set; } = "Engajamento"; // Engajamento, Reconhecimento, Bem-Estar, Cultura

        [Required]
        public DateTime DataAcao { get; set; }

        [Required, MaxLength(20)]
        public string PublicoAlvo { get; set; } = "Todos"; // Todos, Mulheres, Mães, Pais

        // Valor gasto com cada colaborador elegível (usado no orçamento anual)
        [Column(TypeName = "decimal(10,2)")]
        public decimal CustoPorPessoa { get; set; }

        // Validação da gestora: Pendente (cadastrada pela analista), Aprovada ou Recusada
        [Required, MaxLength(20)]
        public string Status { get; set; } = "Aprovada";

        public int ParticipacoesConfirmadas { get; set; } = 0;

        public bool Ativa { get; set; } = true;

        // Analista que propôs a ação (vazio = ação da empresa, criada pela gestora)
        public int? AnalistaId { get; set; }

        [ForeignKey(nameof(AnalistaId))]
        public Usuario? Analista { get; set; }
    }
}
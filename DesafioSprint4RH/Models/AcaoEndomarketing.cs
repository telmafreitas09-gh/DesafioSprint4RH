using System.ComponentModel.DataAnnotations;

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
        public string PublicoAlvo { get; set; } = "Todos"; // Todos, Analista, Gestor

        public int ParticipacoesConfirmadas { get; set; } = 0;

        public bool Ativa { get; set; } = true;
    }
}
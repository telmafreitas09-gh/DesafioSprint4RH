using System.ComponentModel.DataAnnotations;

namespace Sprint4RH.DTOs
{
    public class CriarAcaoEndomarketingRequest
    {
        [Required, MaxLength(120)]
        public string Titulo { get; set; } = string.Empty;

        [Required, MaxLength(500)]
        public string Descricao { get; set; } = string.Empty;

        [Required]
        public string Categoria { get; set; } = "Engajamento";

        [Required]
        public DateTime DataAcao { get; set; }

        public string PublicoAlvo { get; set; } = "Todos";
    }

    public class AcaoEndomarketingResponse
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public DateTime DataAcao { get; set; }
        public string PublicoAlvo { get; set; } = string.Empty;
        public int ParticipacoesConfirmadas { get; set; }
        public bool Ativa { get; set; }
    }
}
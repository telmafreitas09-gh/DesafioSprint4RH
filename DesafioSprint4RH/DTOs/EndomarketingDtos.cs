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

        public string PublicoAlvo { get; set; } = "Todos"; // Todos, Mulheres, Mães, Pais

        [Range(0, 100000)]
        public decimal CustoPorPessoa { get; set; }
    }

    // Gestora aprova ou recusa uma ação cadastrada pela analista
    public class ValidarAcaoRequest
    {
        public bool Aprovar { get; set; }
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
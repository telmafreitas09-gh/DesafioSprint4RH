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

    // Ação com público elegível e custo calculados na hora da consulta
    public class AcaoEndomarketingResponse
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public DateTime DataAcao { get; set; }
        public string Mes { get; set; } = string.Empty;
        public string Publico { get; set; } = string.Empty;
        public int Elegiveis { get; set; }
        public decimal CustoPorPessoa { get; set; }
        public decimal OrcamentoTotal { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PropostaPor { get; set; } = string.Empty;
        public bool Ativa { get; set; }
    }

    // Orçamento anual: só ações aprovadas entram no total; as pendentes aparecem à parte
    public class OrcamentoAnualResponse
    {
        public int TotalAtivos { get; set; }
        public int TotalCampanhas { get; set; }
        public decimal OrcamentoAnualTotal { get; set; }
        public IEnumerable<AcaoEndomarketingResponse> Campanhas { get; set; } = [];
        public int TotalPendentes { get; set; }
        public decimal OrcamentoPendente { get; set; }
    }
}

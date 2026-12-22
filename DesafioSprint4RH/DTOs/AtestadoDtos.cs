using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Sprint4RH.DTOs
{
    // Registro de atestado (multipart/form-data, com o arquivo opcional)
    public class AtestadoUploadDto
    {
        [Required]
        public int FuncionarioId { get; set; }

        [Required]
        public DateOnly DataInicio { get; set; }

        [Range(1, 365, ErrorMessage = "Os dias de afastamento devem ficar entre 1 e 365.")]
        public int DiasAfastamento { get; set; }

        [RegularExpression(@"^[A-Za-z]\d{2}(\.\d{1,2})?$", ErrorMessage = "CID inválido. Use o formato letra + números (ex.: J11 ou M54.5).")]
        public string? Cid { get; set; }

        public IFormFile? Arquivo { get; set; }
    }

    public class AtestadoRegistradoResponse
    {
        public int Id { get; set; }
        public DateOnly DataInicio { get; set; }
        public int DiasAfastamento { get; set; }
        public DateOnly DataRetorno { get; set; }
        public bool ExigeExameRetorno { get; set; }
        public string Mensagem { get; set; } = string.Empty;
    }

    // Linha da lista de afastados
    public class AfastamentoResponse
    {
        public int Id { get; set; }
        public int FuncionarioId { get; set; }
        public string Colaborador { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string AnalistaNome { get; set; } = string.Empty;
        public DateOnly DataAfastamento { get; set; }
        public int DiasAfastamento { get; set; }
        public DateOnly LiberacaoRetorno { get; set; }
        public int DiasParaRetorno { get; set; }
        public bool ExigeExameRetorno { get; set; }
        public string Cid { get; set; } = string.Empty;
        public string Situacao { get; set; } = string.Empty; // Afastado, Aguardando exame de retorno ou Retorno liberado
        public DateOnly? RetornoLiberadoEm { get; set; }
    }

    public class ResumoAtestadosResponse
    {
        public int TotalAtestados { get; set; }
        public int AfastadosHoje { get; set; }
        public int TotalDiasAfastamento { get; set; }
        public IEnumerable<ResumoAtestadosPorArea> PorArea { get; set; } = [];
    }

    public class ResumoAtestadosPorArea
    {
        public string Area { get; set; } = string.Empty;
        public int QuantidadeAtestados { get; set; }
        public int TotalDiasAfastamento { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;

namespace Sprint4RH.DTOs
{
    public class CriarEscalaRequest
    {
        [Required]
        public int FuncionarioId { get; set; }

        [Required]
        public string ModeloEscala { get; set; } = "5x2";

        [Required]
        public DateOnly DataInicioVigencia { get; set; }

        [Required]
        public string DiasFolga { get; set; } = "Sábado e Domingo";
    }

    public class EscalaResponse
    {
        public int Id { get; set; }
        public int FuncionarioId { get; set; }
        public string FuncionarioNome { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string ModeloEscala { get; set; } = string.Empty;
        public DateOnly DataInicioVigencia { get; set; }
        public string DiasFolga { get; set; } = string.Empty;
        public string ObservacaoFeriado { get; set; } = string.Empty;
    }
}

using System.ComponentModel.DataAnnotations;

namespace Sprint4RH.DTOs
{
    public class CriarFuncionarioRequest
    {
        [Required] public string Nome { get; set; } = string.Empty;
        [Required] public string Cpf { get; set; } = string.Empty;
        public string? Email { get; set; } // Se vazio, gera e-mail corporativo automaticamente
        public string Telefone { get; set; } = string.Empty;
        public string Genero { get; set; } = string.Empty;
        [Required] public string Cargo { get; set; } = string.Empty;
        [Required] public string Area { get; set; } = string.Empty;
        [Required] public string TipoContrato { get; set; } = "CLT";
        [Range(0, double.MaxValue)] public decimal SalarioBase { get; set; }
        public decimal ValeTransporte { get; set; }
        public decimal ValeRefeicao { get; set; }
        [Required] public DateOnly DataContratacao { get; set; }
        public string Cep { get; set; } = string.Empty;
        public string Logradouro { get; set; } = string.Empty;
        public string Cidade { get; set; } = string.Empty;
        public string Uf { get; set; } = string.Empty;
        public bool EhMae { get; set; }
        public bool EhPai { get; set; }
        public int? AnalistaId { get; set; } // usado quando a gestora cadastra; a analista fica como responsável automaticamente
        public int? VagaId { get; set; } // preenchido quando o cadastro vem de uma vaga (contratação)

        // Campos financeiros e de avaliação: só são gravados quando quem cadastra é a gestora
        public double NotaDesempenho { get; set; }
    }

    // Edição do colaborador (matrícula não muda; ativo/inativo tem rota própria)
    public class AtualizarFuncionarioRequest
    {
        [Required] public string Nome { get; set; } = string.Empty;
        [Required] public string Cpf { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string Telefone { get; set; } = string.Empty;
        public string Genero { get; set; } = string.Empty;
        [Required] public string Cargo { get; set; } = string.Empty;
        [Required] public string Area { get; set; } = string.Empty;
        [Required] public string TipoContrato { get; set; } = "CLT";
        public string Cep { get; set; } = string.Empty;
        public string Logradouro { get; set; } = string.Empty;
        public string Cidade { get; set; } = string.Empty;
        public string Uf { get; set; } = string.Empty;
        public bool EhMae { get; set; }
        public bool EhPai { get; set; }
        public int? AnalistaId { get; set; } // só a gestora troca a analista responsável

        // Campos financeiros e de avaliação: só são alterados pela gestora
        public decimal SalarioBase { get; set; }
        public decimal ValeTransporte { get; set; }
        public decimal ValeRefeicao { get; set; }
        public double NotaDesempenho { get; set; }
    }

    // Ativar ou inativar colaborador (exclusivo Gestor)
    public class AlterarStatusRequest
    {
        public bool Ativo { get; set; }
    }

    // Visão Analista: dados cadastrais (sem salários, benefícios e avaliação)
    public class FuncionarioAnalistaResponse
    {
        public int Id { get; set; }
        public string Matricula { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Cpf { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public string Cargo { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string TipoContrato { get; set; } = string.Empty;
        public DateOnly DataContratacao { get; set; }
        public string Genero { get; set; } = string.Empty;
        public bool EhMae { get; set; }
        public bool EhPai { get; set; }
        public string Cep { get; set; } = string.Empty;
        public string Logradouro { get; set; } = string.Empty;
        public string Cidade { get; set; } = string.Empty;
        public string Uf { get; set; } = string.Empty;
        public string EnderecoCompleto { get; set; } = string.Empty;
        public bool Ativo { get; set; }
        public int? AnalistaId { get; set; }
        public string AnalistaNome { get; set; } = string.Empty;
    }

    // Visão Gestor: ficha completa com salários, benefícios e avaliação de desempenho
    public class FuncionarioGestorResponse : FuncionarioAnalistaResponse
    {
        public decimal SalarioBase { get; set; }
        public decimal ValeTransporte { get; set; }
        public decimal ValeRefeicao { get; set; }
        public decimal CustoTotalMensal { get; set; }
        public double NotaDesempenho { get; set; }
    }

    public class DashboardGestorResponse
    {
        public int TotalAtivos { get; set; }
        public int TotalDesligados { get; set; }
        public decimal FolhaSalarialTotal { get; set; }
        public double MediaDesempenho { get; set; }
        public Dictionary<string, int> FuncionariosPorArea { get; set; } = new();
        public Dictionary<string, int> FuncionariosPorContrato { get; set; } = new();
    }
}
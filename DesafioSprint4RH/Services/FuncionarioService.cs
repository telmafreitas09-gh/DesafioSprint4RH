using Sprint4RH.DTOs;
using Sprint4RH.Models;
using Sprint4RH.Repositories;

namespace Sprint4RH.Services
{
    public class FuncionarioService
    {
        private readonly IFuncionarioRepository _funcRepo;

        public FuncionarioService(IFuncionarioRepository funcRepo)
        {
            _funcRepo = funcRepo;
        }

        public async Task<FuncionarioGestorResponse> CadastrarAsync(CriarFuncionarioRequest request)
        {
            var cpfLimpo = request.Cpf.Trim();
            if (await _funcRepo.CpfExisteAsync(cpfLimpo))
                throw new InvalidOperationException("Já existe um funcionário cadastrado com este CPF.");

            var todos = (await _funcRepo.ObterTodosAsync()).ToList();
            var proximoNumero = todos.Count + 1;
            var matricula = $"RH-{DateTime.UtcNow.Year}-{proximoNumero:D4}";

            var emailFinal = string.IsNullOrWhiteSpace(request.Email)
                ? GerarEmailCorporativo(request.Nome)
                : request.Email.Trim().ToLower();

            var funcionario = new Funcionario
            {
                Matricula = matricula,
                Nome = request.Nome.Trim(),
                Cpf = cpfLimpo,
                Email = emailFinal,
                Telefone = request.Telefone.Trim(),
                Genero = request.Genero.Trim(),
                Cargo = request.Cargo.Trim(),
                Area = request.Area.Trim(),
                TipoContrato = request.TipoContrato.Trim(),
                SalarioBase = request.SalarioBase,
                ValeTransporte = request.ValeTransporte,
                ValeRefeicao = request.ValeRefeicao,
                DataContratacao = request.DataContratacao,
                Cep = request.Cep.Trim(),
                Logradouro = string.IsNullOrWhiteSpace(request.Logradouro) ? "Não informado" : request.Logradouro.Trim(),
                Cidade = string.IsNullOrWhiteSpace(request.Cidade) ? "Não informada" : request.Cidade.Trim(),
                Uf = string.IsNullOrWhiteSpace(request.Uf) ? "--" : request.Uf.Trim().ToUpper(),
                NotaDesempenho = Math.Clamp(request.NotaDesempenho, 1.0, 5.0),
                Ativo = true
            };

            await _funcRepo.AdicionarAsync(funcionario);
            return MapearGestor(funcionario);
        }

        public async Task<IEnumerable<FuncionarioAnalistaResponse>> ListarVisaoAnalistaAsync()
        {
            var ativos = await _funcRepo.ObterAtivosAsync();
            return ativos.Select(MapearAnalista);
        }

        public async Task<IEnumerable<FuncionarioGestorResponse>> ListarVisaoGestorAsync()
        {
            var todos = await _funcRepo.ObterTodosAsync();
            return todos.Select(MapearGestor);
        }

        public async Task<FuncionarioGestorResponse> AtualizarAsync(int id, AtualizarFuncionarioRequest request)
        {
            var func = await _funcRepo.ObterPorIdAsync(id)
                ?? throw new KeyNotFoundException("Funcionário não encontrado.");

            func.Cargo = request.Cargo.Trim();
            func.Area = request.Area.Trim();
            func.TipoContrato = request.TipoContrato.Trim();
            func.SalarioBase = request.SalarioBase;
            func.ValeTransporte = request.ValeTransporte;
            func.ValeRefeicao = request.ValeRefeicao;
            func.NotaDesempenho = Math.Clamp(request.NotaDesempenho, 1.0, 5.0);
            func.Ativo = request.Ativo;

            await _funcRepo.AtualizarAsync(func);
            return MapearGestor(func);
        }

        public async Task<DashboardGestorResponse> ObterIndicadoresDashboardAsync()
        {
            var todos = (await _funcRepo.ObterTodosAsync()).ToList();
            var ativos = todos.Where(f => f.Ativo).ToList();

            return new DashboardGestorResponse
            {
                TotalAtivos = ativos.Count,
                TotalDesligados = todos.Count(f => !f.Ativo),
                FolhaSalarialTotal = ativos.Sum(f => f.SalarioBase + f.ValeTransporte + f.ValeRefeicao),
                MediaDesempenho = ativos.Count > 0 ? Math.Round(ativos.Average(f => f.NotaDesempenho), 2) : 0,
                FuncionariosPorArea = ativos
                    .GroupBy(f => f.Area)
                    .ToDictionary(g => g.Key, g => g.Count()),
                FuncionariosPorContrato = ativos
                    .GroupBy(f => f.TipoContrato)
                    .ToDictionary(g => g.Key, g => g.Count())
            };
        }

        private static string GerarEmailCorporativo(string nomeCompleto)
        {
            var partes = nomeCompleto.Trim().ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length == 0) return "colaborador@empresa.com.br";
            if (partes.Length == 1) return $"{partes[0]}@empresa.com.br";
            return $"{partes[0]}.{partes[^1]}@empresa.com.br";
        }

        private static FuncionarioAnalistaResponse MapearAnalista(Funcionario f) => new()
        {
            Id = f.Id,
            Matricula = f.Matricula,
            Nome = f.Nome,
            Email = f.Email,
            Telefone = f.Telefone,
            Cargo = f.Cargo,
            Area = f.Area,
            TipoContrato = f.TipoContrato,
            DataContratacao = f.DataContratacao,
            EnderecoCompleto = $"{f.Logradouro} - {f.Cidade}/{f.Uf} (CEP: {f.Cep})",
            Ativo = f.Ativo
        };

        private static FuncionarioGestorResponse MapearGestor(Funcionario f) => new()
        {
            Id = f.Id,
            Matricula = f.Matricula,
            Nome = f.Nome,
            Cpf = f.Cpf,
            Email = f.Email,
            Telefone = f.Telefone,
            Genero = f.Genero,
            Cargo = f.Cargo,
            Area = f.Area,
            TipoContrato = f.TipoContrato,
            SalarioBase = f.SalarioBase,
            ValeTransporte = f.ValeTransporte,
            ValeRefeicao = f.ValeRefeicao,
            CustoTotalMensal = f.SalarioBase + f.ValeTransporte + f.ValeRefeicao,
            DataContratacao = f.DataContratacao,
            EnderecoCompleto = $"{f.Logradouro} - {f.Cidade}/{f.Uf} (CEP: {f.Cep})",
            NotaDesempenho = f.NotaDesempenho,
            Ativo = f.Ativo
        };
    }
}
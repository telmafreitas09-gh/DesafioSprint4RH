using System.Globalization;
using System.Text;
using Sprint4RH.DTOs;
using Sprint4RH.Models;
using Sprint4RH.Repositories;

namespace Sprint4RH.Services
{
    public class FuncionarioService
    {
        // Salários acima deste valor só a gestora vê e informa
        public const decimal LimiteSalarioAnalista = 10000m;

        private readonly IFuncionarioRepository _funcRepo;
        private readonly IVagaRepository _vagaRepo;

        public FuncionarioService(IFuncionarioRepository funcRepo, IVagaRepository vagaRepo)
        {
            _funcRepo = funcRepo;
            _vagaRepo = vagaRepo;
        }

        // Cadastro feito pela gestora ou pela analista.
        // O salário é obrigatório; a analista informa até R$ 10.000 e a nota de desempenho é da gestora.
        public async Task<FuncionarioAnalistaResponse> CadastrarAsync(CriarFuncionarioRequest request, bool ehGestor, int usuarioId)
        {
            // Formato dos dados: letras onde é texto, números onde é número (CPF com 11)
            var cpfLimpo = DadosValidacao.FormatarCpf(request.Cpf);
            var nome = DadosValidacao.ExigirLetras(request.Nome, "nome");

            if (await _funcRepo.CpfExisteAsync(cpfLimpo))
                throw new InvalidOperationException("Já existe um funcionário cadastrado com este CPF.");

            var todos = (await _funcRepo.ObterTodosAsync()).ToList();
            var proximoNumero = todos.Count == 0 ? 1 : todos.Max(f => f.Id) + 1;
            var matricula = $"RH-{DateTime.Now.Year}-{proximoNumero:D4}";

            var funcionario = new Funcionario
            {
                Matricula = matricula,
                Nome = nome,
                Cpf = cpfLimpo,
                Email = DefinirEmail(request.Email, nome),
                Telefone = DadosValidacao.FormatarTelefone(request.Telefone),
                Genero = TextoOuPadrao(request.Genero, "Não informado"),
                Cargo = DadosValidacao.ExigirLetras(request.Cargo, "cargo"),
                Area = DadosValidacao.ExigirLetras(request.Area, "área"),
                TipoContrato = request.TipoContrato.Trim(),
                DataContratacao = request.DataContratacao,
                Cep = DadosValidacao.FormatarCep(request.Cep),
                Logradouro = TextoOuPadrao(request.Logradouro, "Não informado"),
                Cidade = TextoOuPadrao(DadosValidacao.ExigirLetras(request.Cidade, "cidade", obrigatorio: false), "Não informada"),
                Uf = FormatarUf(request.Uf),
                EhMae = request.EhMae,
                EhPai = request.EhPai,
                Ativo = true,
                // A analista que cadastra vira a responsável; a gestora escolhe a analista
                AnalistaId = ehGestor ? request.AnalistaId : usuarioId
            };

            AplicarRemuneracao(funcionario, request.SalarioBase, request.ValeTransporte, request.ValeRefeicao,
                request.SalarioPelaGestora, ehGestor);

            if (ehGestor)
                funcionario.NotaDesempenho = NotaValida(request.NotaDesempenho);

            // Contratação por vaga: baixa o saldo e fecha a vaga quando todas as posições forem preenchidas
            if (request.VagaId.HasValue)
                await PreencherVagaAsync(funcionario, request.VagaId.Value, ehGestor, usuarioId);

            await _funcRepo.AdicionarAsync(funcionario);
            return ehGestor ? MapearGestor(funcionario) : MapearAnalista(funcionario);
        }

        private async Task PreencherVagaAsync(Funcionario funcionario, int vagaId, bool ehGestor, int usuarioId)
        {
            var vaga = await _vagaRepo.ObterPorIdAsync(vagaId)
                ?? throw new InvalidOperationException("Vaga não encontrada.");

            if (!ehGestor && vaga.AnalistaId != usuarioId)
                throw new InvalidOperationException("Esta vaga não é sua.");

            // Quem contrata depende do salário da vaga: até R$ 10.000 a analista; acima, a gestora
            if (ehGestor && !vaga.SalarioAcimaDoLimite)
                throw new InvalidOperationException("Vaga com salário de até R$ 10.000,00: a contratação é feita pela analista responsável.");

            if (!ehGestor && vaga.SalarioAcimaDoLimite)
                throw new InvalidOperationException("Vaga com salário acima de R$ 10.000,00: a contratação é feita pela gestora.");

            if (vaga.SalarioAcimaDoLimite && funcionario.SalarioBase <= LimiteSalarioAnalista)
                throw new InvalidOperationException("Esta vaga é para salário acima de R$ 10.000,00. Confira o salário base.");

            // Baixa o saldo; a vaga fecha sozinha quando todas as posições forem preenchidas
            vaga.PreencherUmaPosicao(DateOnly.FromDateTime(DateTime.Today));

            // O contratado entra na carteira da analista dona da vaga
            funcionario.VagaId = vaga.Id;
            funcionario.AnalistaId = vaga.AnalistaId;
        }

        // A analista vê apenas os colaboradores ativos da carteira dela
        public async Task<IEnumerable<FuncionarioAnalistaResponse>> ListarVisaoAnalistaAsync(int analistaId)
        {
            var ativos = await _funcRepo.ObterAtivosAsync();
            return ativos.Where(f => f.AnalistaId == analistaId).Select(MapearAnalista);
        }

        public async Task<IEnumerable<FuncionarioGestorResponse>> ListarVisaoGestorAsync()
        {
            var todos = await _funcRepo.ObterTodosAsync();
            return todos.Select(MapearGestor);
        }

        // Edição feita pela gestora ou pela analista (a analista não altera dados financeiros)
        public async Task<FuncionarioAnalistaResponse> AtualizarAsync(int id, AtualizarFuncionarioRequest request, bool ehGestor, int usuarioId)
        {
            var func = await _funcRepo.ObterPorIdAsync(id)
                ?? throw new KeyNotFoundException("Funcionário não encontrado.");

            // Analista só edita colaboradores da própria carteira
            if (!ehGestor && func.AnalistaId != usuarioId)
                throw new UnauthorizedAccessException("Este colaborador não pertence à sua carteira.");

            // Se o CPF mudou, não pode repetir o de outro colaborador
            var novoCpf = DadosValidacao.FormatarCpf(request.Cpf);
            var nome = DadosValidacao.ExigirLetras(request.Nome, "nome");
            if (novoCpf != func.Cpf && await _funcRepo.CpfExisteAsync(novoCpf))
                throw new InvalidOperationException("Já existe um funcionário cadastrado com este CPF.");

            func.Cpf = novoCpf;
            func.Nome = nome;
            func.Email = DefinirEmail(request.Email, nome);
            func.Telefone = DadosValidacao.FormatarTelefone(request.Telefone);
            func.Genero = TextoOuPadrao(request.Genero, "Não informado");
            func.Cargo = DadosValidacao.ExigirLetras(request.Cargo, "cargo");
            func.Area = DadosValidacao.ExigirLetras(request.Area, "área");
            func.TipoContrato = request.TipoContrato.Trim();
            func.Cep = DadosValidacao.FormatarCep(request.Cep);
            func.Logradouro = TextoOuPadrao(request.Logradouro, "Não informado");
            func.Cidade = TextoOuPadrao(DadosValidacao.ExigirLetras(request.Cidade, "cidade", obrigatorio: false), "Não informada");
            func.Uf = FormatarUf(request.Uf);
            func.EhMae = request.EhMae;
            func.EhPai = request.EhPai;

            if (ehGestor)
            {
                func.AnalistaId = request.AnalistaId;
                func.NotaDesempenho = NotaValida(request.NotaDesempenho);
            }

            // Salário acima de R$ 10.000 a analista não vê nem altera
            if (ehGestor || func.SalarioBase <= LimiteSalarioAnalista)
                AplicarRemuneracao(func, request.SalarioBase, request.ValeTransporte, request.ValeRefeicao,
                    request.SalarioPelaGestora, ehGestor);

            await _funcRepo.AtualizarAsync(func);
            return ehGestor ? MapearGestor(func) : MapearAnalista(func);
        }

        public async Task<FuncionarioGestorResponse> AlterarStatusAsync(int id, bool ativo)
        {
            var func = await _funcRepo.ObterPorIdAsync(id)
                ?? throw new KeyNotFoundException("Funcionário não encontrado.");

            func.Ativo = ativo;
            await _funcRepo.AtualizarAsync(func);
            return MapearGestor(func);
        }

        // Exclusão definitiva do colaborador (exclusivo Gestor)
        public async Task ExcluirAsync(int id)
        {
            var func = await _funcRepo.ObterPorIdAsync(id)
                ?? throw new KeyNotFoundException("Funcionário não encontrado.");

            await _funcRepo.RemoverAsync(func);
        }

        public async Task<DashboardGestorResponse> ObterIndicadoresDashboardAsync()
        {
            var todos = (await _funcRepo.ObterTodosAsync()).ToList();
            var ativos = todos.Where(f => f.Ativo).ToList();

            // Nota 0 significa "ainda não avaliado" e fica fora da média
            var avaliados = ativos.Where(f => f.NotaDesempenho > 0).ToList();

            return new DashboardGestorResponse
            {
                TotalAtivos = ativos.Count,
                TotalDesligados = todos.Count(f => !f.Ativo),
                FolhaSalarialTotal = ativos.Sum(f => f.SalarioBase + f.ValeTransporte + f.ValeRefeicao),
                MediaDesempenho = avaliados.Count > 0 ? Math.Round(avaliados.Average(f => f.NotaDesempenho), 2) : 0,
                FuncionariosPorArea = ativos
                    .GroupBy(f => f.Area)
                    .ToDictionary(g => g.Key, g => g.Count()),
                FuncionariosPorContrato = ativos
                    .GroupBy(f => f.TipoContrato)
                    .ToDictionary(g => g.Key, g => g.Count())
            };
        }

        // Regras da remuneração (custo mensal = salário + vale-transporte + vale-refeição)
        private static void AplicarRemuneracao(Funcionario f, decimal salario, decimal vt, decimal vr,
            bool salarioPelaGestora, bool ehGestor)
        {
            if (vt < 0 || vr < 0)
                throw new InvalidOperationException("Os benefícios não podem ser negativos.");

            // Analista marcou que o salário passa de R$ 10.000: fica pendente para a gestora
            if (!ehGestor && salarioPelaGestora)
            {
                f.SalarioBase = 0;
                f.ValeTransporte = 0;
                f.ValeRefeicao = 0;
                return;
            }

            if (salario <= 0)
                throw new InvalidOperationException("Informe o salário base: ele é obrigatório para o custo mensal.");

            if (!ehGestor && salario > LimiteSalarioAnalista)
                throw new InvalidOperationException(
                    "Salário acima de R$ 10.000,00 é informado pela gestora. Marque a opção \"Salário acima de R$ 10 mil\".");

            f.SalarioBase = salario;
            f.ValeTransporte = vt;
            f.ValeRefeicao = vr;
        }

        // Nota de 1 a 5; 0 = ainda não avaliado
        private static double NotaValida(double nota) => nota <= 0 ? 0 : Math.Clamp(nota, 1.0, 5.0);

        // UF: duas letras (ex.: BA); vazio vira "--"
        private static string FormatarUf(string? uf)
        {
            var sigla = (uf ?? string.Empty).Trim().ToUpper();
            if (sigla.Length == 0) return "--";
            if (sigla.Length != 2 || !sigla.All(char.IsLetter))
                throw new InvalidOperationException("A UF deve ter 2 letras (ex.: BA).");
            return sigla;
        }

        private static string TextoOuPadrao(string? texto, string padrao) =>
            string.IsNullOrWhiteSpace(texto) ? padrao : texto.Trim();

        private static string DefinirEmail(string? email, string nome) =>
            string.IsNullOrWhiteSpace(email) ? GerarEmailCorporativo(nome) : email.Trim().ToLower();

        // Gera nome.sobrenome@empresa.com.br, sem acentos
        private static string GerarEmailCorporativo(string nomeCompleto)
        {
            var semAcento = new string(nomeCompleto.Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                .ToArray());

            var partes = semAcento.Trim().ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length == 0) return "colaborador@empresa.com.br";
            if (partes.Length == 1) return $"{partes[0]}@empresa.com.br";
            return $"{partes[0]}.{partes[^1]}@empresa.com.br";
        }

        private static FuncionarioAnalistaResponse MapearAnalista(Funcionario f) => new()
        {
            Id = f.Id,
            Matricula = f.Matricula,
            Nome = f.Nome,
            Cpf = f.Cpf,
            Email = f.Email,
            Telefone = f.Telefone,
            Cargo = f.Cargo,
            Area = f.Area,
            TipoContrato = f.TipoContrato,
            DataContratacao = f.DataContratacao,
            Genero = f.Genero,
            EhMae = f.EhMae,
            EhPai = f.EhPai,
            Cep = f.Cep,
            Logradouro = f.Logradouro,
            Cidade = f.Cidade,
            Uf = f.Uf,
            EnderecoCompleto = $"{f.Logradouro} - {f.Cidade}/{f.Uf} (CEP: {f.Cep})",
            Ativo = f.Ativo,
            AnalistaId = f.AnalistaId,
            AnalistaNome = f.Analista?.Nome ?? "",
            // Acima de R$ 10.000 a analista não recebe os valores
            SalarioRestrito = f.SalarioBase > LimiteSalarioAnalista,
            SalarioPendente = f.SalarioBase == 0,
            SalarioBase = f.SalarioBase > LimiteSalarioAnalista ? null : f.SalarioBase,
            ValeTransporte = f.SalarioBase > LimiteSalarioAnalista ? null : f.ValeTransporte,
            ValeRefeicao = f.SalarioBase > LimiteSalarioAnalista ? null : f.ValeRefeicao,
            CustoTotalMensal = f.SalarioBase > LimiteSalarioAnalista ? null : f.SalarioBase + f.ValeTransporte + f.ValeRefeicao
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
            EhMae = f.EhMae,
            EhPai = f.EhPai,
            Cargo = f.Cargo,
            Area = f.Area,
            TipoContrato = f.TipoContrato,
            SalarioBase = f.SalarioBase,
            ValeTransporte = f.ValeTransporte,
            ValeRefeicao = f.ValeRefeicao,
            CustoTotalMensal = f.SalarioBase + f.ValeTransporte + f.ValeRefeicao,
            DataContratacao = f.DataContratacao,
            Cep = f.Cep,
            Logradouro = f.Logradouro,
            Cidade = f.Cidade,
            Uf = f.Uf,
            EnderecoCompleto = $"{f.Logradouro} - {f.Cidade}/{f.Uf} (CEP: {f.Cep})",
            NotaDesempenho = f.NotaDesempenho,
            Ativo = f.Ativo,
            AnalistaId = f.AnalistaId,
            AnalistaNome = f.Analista?.Nome ?? "",
            SalarioRestrito = f.SalarioBase > LimiteSalarioAnalista,
            SalarioPendente = f.SalarioBase == 0
        };
    }
}

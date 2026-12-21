using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Sprint4RH.Data;
using Sprint4RH.DTOs;
using Sprint4RH.Models;
using Sprint4RH.Repositories;

namespace Sprint4RH.Services
{
    public class FuncionarioService
    {
        private readonly IFuncionarioRepository _funcRepo;
        private readonly AppDbContext _context;

        public FuncionarioService(IFuncionarioRepository funcRepo, AppDbContext context)
        {
            _funcRepo = funcRepo;
            _context = context;
        }

        // Cadastro feito pela gestora ou pela analista.
        // Salário, benefícios e nota de desempenho só são gravados quando quem cadastra é a gestora.
        public async Task<FuncionarioAnalistaResponse> CadastrarAsync(CriarFuncionarioRequest request, bool ehGestor, int usuarioId)
        {
            var cpfLimpo = request.Cpf.Trim();
            if (await _funcRepo.CpfExisteAsync(cpfLimpo))
                throw new InvalidOperationException("Já existe um funcionário cadastrado com este CPF.");

            var todos = (await _funcRepo.ObterTodosAsync()).ToList();
            var proximoNumero = todos.Count == 0 ? 1 : todos.Max(f => f.Id) + 1;
            var matricula = $"RH-{DateTime.Now.Year}-{proximoNumero:D4}";

            var funcionario = new Funcionario
            {
                Matricula = matricula,
                Nome = request.Nome.Trim(),
                Cpf = cpfLimpo,
                Email = DefinirEmail(request.Email, request.Nome),
                Telefone = request.Telefone.Trim(),
                Genero = TextoOuPadrao(request.Genero, "Não informado"),
                Cargo = request.Cargo.Trim(),
                Area = request.Area.Trim(),
                TipoContrato = request.TipoContrato.Trim(),
                DataContratacao = request.DataContratacao,
                Cep = request.Cep.Trim(),
                Logradouro = TextoOuPadrao(request.Logradouro, "Não informado"),
                Cidade = TextoOuPadrao(request.Cidade, "Não informada"),
                Uf = string.IsNullOrWhiteSpace(request.Uf) ? "--" : request.Uf.Trim().ToUpper(),
                EhMae = request.EhMae,
                EhPai = request.EhPai,
                Ativo = true,
                // A analista que cadastra vira a responsável; a gestora escolhe a analista
                AnalistaId = ehGestor ? request.AnalistaId : usuarioId
            };

            if (ehGestor)
            {
                funcionario.SalarioBase = request.SalarioBase;
                funcionario.ValeTransporte = request.ValeTransporte;
                funcionario.ValeRefeicao = request.ValeRefeicao;
                funcionario.NotaDesempenho = NotaValida(request.NotaDesempenho);
            }

            // Contratação por vaga: baixa o saldo e fecha a vaga quando todas as posições forem preenchidas
            if (request.VagaId.HasValue)
                await PreencherVagaAsync(funcionario, request.VagaId.Value, ehGestor, usuarioId);

            await _funcRepo.AdicionarAsync(funcionario);
            return ehGestor ? MapearGestor(funcionario) : MapearAnalista(funcionario);
        }

        private async Task PreencherVagaAsync(Funcionario funcionario, int vagaId, bool ehGestor, int usuarioId)
        {
            var vaga = await _context.Vagas.FirstOrDefaultAsync(v => v.Id == vagaId)
                ?? throw new InvalidOperationException("Vaga não encontrada.");

            if (!ehGestor && vaga.AnalistaId != usuarioId)
                throw new InvalidOperationException("Esta vaga não é sua.");

            if (vaga.Status != "Aberta" || vaga.Saldo == 0)
                throw new InvalidOperationException("Esta vaga não tem mais posições em aberto.");

            vaga.PosicoesPreenchidas++;
            if (vaga.Saldo == 0)
            {
                vaga.Status = "Fechada";
                vaga.DataFechamento = DateOnly.FromDateTime(DateTime.Today);
            }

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
            var novoCpf = request.Cpf.Trim();
            if (novoCpf != func.Cpf && await _funcRepo.CpfExisteAsync(novoCpf))
                throw new InvalidOperationException("Já existe um funcionário cadastrado com este CPF.");

            func.Cpf = novoCpf;
            func.Nome = request.Nome.Trim();
            func.Email = DefinirEmail(request.Email, request.Nome);
            func.Telefone = request.Telefone.Trim();
            func.Genero = TextoOuPadrao(request.Genero, "Não informado");
            func.Cargo = request.Cargo.Trim();
            func.Area = request.Area.Trim();
            func.TipoContrato = request.TipoContrato.Trim();
            func.Cep = request.Cep.Trim();
            func.Logradouro = TextoOuPadrao(request.Logradouro, "Não informado");
            func.Cidade = TextoOuPadrao(request.Cidade, "Não informada");
            func.Uf = string.IsNullOrWhiteSpace(request.Uf) ? "--" : request.Uf.Trim().ToUpper();
            func.EhMae = request.EhMae;
            func.EhPai = request.EhPai;

            if (ehGestor)
            {
                func.AnalistaId = request.AnalistaId;
                func.SalarioBase = request.SalarioBase;
                func.ValeTransporte = request.ValeTransporte;
                func.ValeRefeicao = request.ValeRefeicao;
                func.NotaDesempenho = NotaValida(request.NotaDesempenho);
            }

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

        // Nota de 1 a 5; 0 = ainda não avaliado
        private static double NotaValida(double nota) => nota <= 0 ? 0 : Math.Clamp(nota, 1.0, 5.0);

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
            AnalistaNome = f.Analista?.Nome ?? ""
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
            AnalistaNome = f.Analista?.Nome ?? ""
        };
    }
}

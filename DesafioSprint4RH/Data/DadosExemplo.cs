using Microsoft.EntityFrameworkCore;
using Sprint4RH.Models;

namespace Sprint4RH.Data
{
    // Carteira de exemplo de cada analista (7 colaboradores por analista), com escala de folga e alguns afastamentos.
    // Cada colaborador só é criado se o CPF dele ainda não existir: rodar de novo não duplica nada.
    public static class DadosExemplo
    {
        private record Colaborador(
            string Nome, string Genero, string Cargo, string Area, string Contrato,
            decimal Salario, decimal Vt, decimal Vr, string Admissao,
            string Cep, string Logradouro, string Cidade,
            bool Mae = false, bool Pai = false, double Nota = 0, string Folga = "Sábado e Domingo");

        private static readonly Dictionary<string, Colaborador[]> Carteiras = new()
        {
            ["mariana@rh.com"] = new Colaborador[]
            {
                new("Juliana Santos Rocha", "Feminino", "Vendedor", "Vendas", "CLT", 2200, 180, 600, "2023-02-06", "40140-110", "Avenida Sete de Setembro, Centro", "Salvador", Mae: true, Nota: 4.5, Folga: "Segunda e Terça"),
                new("Pedro Henrique Alves", "Masculino", "Vendedor", "Vendas", "CLT", 2200, 180, 600, "2024-05-13", "41820-020", "Avenida Tancredo Neves, Caminho das Árvores", "Salvador", Nota: 3.9, Folga: "Terça e Quarta"),
                new("Camila Ferreira Lima", "Feminino", "Supervisor", "Vendas", "CLT", 4800, 220, 700, "2021-09-01", "41750-000", "Avenida Paralela, Imbuí", "Salvador", Mae: true, Nota: 4.7, Folga: "Domingo e Segunda"),
                new("Lucas Martins Souza", "Masculino", "Estoquista", "Estoque", "CLT", 1900, 180, 600, "2025-03-17", "42700-000", "Rua Praia de Itapuã, Vilas do Atlântico", "Lauro de Freitas", Pai: true, Nota: 4.1, Folga: "Quarta e Quinta"),
                new("Beatriz Nunes Carvalho", "Feminino", "Auxiliar Administrativo", "Administrativo", "CLT", 2000, 180, 600, "2024-08-05", "40050-000", "Avenida Joana Angélica, Nazaré", "Salvador", Nota: 4.3),
                new("Rafael Gomes Pinto", "Masculino", "Vendedor", "Vendas", "Temporário", 2000, 180, 600, "2026-11-03", "41940-000", "Rua Visconde de Itaborahy, Amaralina", "Salvador", Folga: "Quinta e Sexta"),
                new("Gabriela Ribeiro Dias", "Feminino", "Vendedor", "Vendas", "Estágio", 1200, 150, 0, "2026-07-01", "40170-110", "Rua Marques de Leão, Barra", "Salvador", Folga: "Sexta e Sábado")
            },
            ["rodrigo@rh.com"] = new Colaborador[]
            {
                new("Marcos Vinícius Teixeira", "Masculino", "Líder de Equipe", "Estoque", "CLT", 3800, 220, 700, "2020-04-14", "43700-000", "Avenida Jorge Amado, Centro", "Simões Filho", Pai: true, Nota: 4.6, Folga: "Domingo e Segunda"),
                new("Patrícia Moreira Silva", "Feminino", "Estoquista", "Estoque", "CLT", 1900, 180, 600, "2023-10-09", "42800-000", "Rua Direta, Centro", "Camaçari", Mae: true, Nota: 4.2, Folga: "Segunda e Terça"),
                new("Diego Araújo Barbosa", "Masculino", "Estoquista", "Estoque", "CLT", 1900, 180, 600, "2024-01-22", "42800-000", "Avenida Radial A, Centro", "Camaçari", Nota: 3.6, Folga: "Terça e Quarta"),
                new("Vanessa Cardoso Melo", "Feminino", "Auxiliar Administrativo", "Administrativo", "CLT", 2000, 180, 600, "2022-06-20", "40301-110", "Rua Lima e Silva, Liberdade", "Salvador", Mae: true, Nota: 4.4),
                new("Thiago Rocha Monteiro", "Masculino", "Vendedor", "Vendas", "CLT", 2200, 180, 600, "2025-02-10", "41180-000", "Avenida San Martin, Fazenda Grande", "Salvador", Pai: true, Nota: 4.0, Folga: "Quarta e Quinta"),
                new("Aline Batista Freitas", "Feminino", "Vendedor", "Vendas", "CLT", 2200, 180, 600, "2025-09-15", "41500-000", "Avenida Aliomar Baleeiro, São Cristóvão", "Salvador", Nota: 3.8, Folga: "Quinta e Sexta"),
                new("Felipe Castro Nogueira", "Masculino", "Estoquista", "Estoque", "Aprendiz", 1100, 150, 0, "2026-08-03", "42700-000", "Rua Itagi, Itinga", "Lauro de Freitas", Folga: "Sexta e Sábado")
            },
            ["ana@rh.com"] = new Colaborador[]
            {
                new("Renata Azevedo Prado", "Feminino", "Gerente de Loja", "Vendas", "CLT", 12500, 300, 900, "2019-03-11", "41810-000", "Avenida Magalhães Neto, Pituba", "Salvador", Mae: true, Nota: 4.9, Folga: "Domingo e Segunda"),
                new("Bruno Lopes Andrade", "Masculino", "Supervisor", "Estoque", "CLT", 4800, 220, 700, "2021-11-08", "41720-000", "Rua Professor Pinto de Aguiar, Patamares", "Salvador", Pai: true, Nota: 4.5, Folga: "Segunda e Terça"),
                new("Larissa Mendes Campos", "Feminino", "Vendedor", "Vendas", "CLT", 2200, 180, 600, "2024-03-04", "41830-000", "Rua Ceará, Pituba", "Salvador", Nota: 4.1, Folga: "Terça e Quarta"),
                new("Eduardo Pires Cunha", "Masculino", "Auxiliar Administrativo", "Administrativo", "CLT", 2000, 180, 600, "2023-07-17", "40255-000", "Avenida Vasco da Gama, Brotas", "Salvador", Nota: 3.7),
                new("Tatiane Reis Fonseca", "Feminino", "Analista de Departamento Pessoal", "Recursos Humanos", "CLT", 3500, 220, 700, "2022-02-14", "40080-000", "Rua Chile, Centro Histórico", "Salvador", Mae: true, Nota: 4.6),
                new("Gustavo Farias Leal", "Masculino", "Vendedor", "Vendas", "CLT", 2200, 180, 600, "2025-06-02", "41940-000", "Rua Doutor Augusto Lopes Pontes, Costa Azul", "Salvador", Nota: 3.9, Folga: "Quarta e Quinta"),
                new("Isabela Duarte Viana", "Feminino", "Vendedor", "Vendas", "Temporário", 2000, 180, 600, "2026-11-10", "41750-000", "Rua das Hortênsias, Pituba", "Salvador", Folga: "Quinta e Sexta")
            },
            ["joao@rh.com"] = new Colaborador[]
            {
                new("Ricardo Vasconcelos Brito", "Masculino", "Coordenador de Tecnologia", "Tecnologia", "CLT", 11800, 300, 900, "2020-08-03", "41820-000", "Avenida Tancredo Neves, Caminho das Árvores", "Salvador", Pai: true, Nota: 4.8),
                new("Sabrina Costa Matos", "Feminino", "Desenvolvedor", "Tecnologia", "CLT", 6200, 250, 800, "2023-04-10", "41770-000", "Rua Edístio Pondé, Stiep", "Salvador", Nota: 4.6),
                new("André Luiz Peixoto", "Masculino", "Analista de Suporte", "Tecnologia", "CLT", 3400, 220, 700, "2024-09-23", "42700-000", "Avenida Santos Dumont, Centro", "Lauro de Freitas", Pai: true, Nota: 4.0),
                new("Priscila Amaral Souto", "Feminino", "Auxiliar Administrativo", "Administrativo", "CLT", 2000, 180, 600, "2022-12-05", "40015-000", "Avenida Estados Unidos, Comércio", "Salvador", Mae: true, Nota: 4.3),
                new("Leonardo Barros Queiroz", "Masculino", "Vendedor", "Vendas", "CLT", 2200, 180, 600, "2025-04-07", "40450-000", "Avenida Afrânio Peixoto, Calçada", "Salvador", Nota: 3.5, Folga: "Segunda e Terça"),
                new("Mônica Tavares Rangel", "Feminino", "Vendedor", "Vendas", "CLT", 2200, 180, 600, "2023-01-16", "40330-000", "Rua Saldanha Marinho, Caixa D'Água", "Salvador", Mae: true, Nota: 4.4, Folga: "Terça e Quarta"),
                new("Caio Fernandes Rezende", "Masculino", "Desenvolvedor", "Tecnologia", "Estágio", 1500, 150, 0, "2026-06-01", "41770-000", "Rua Aristides Novis, Federação", "Salvador")
            }
        };

        public static async Task CriarAsync(AppDbContext db)
        {
            var hoje = DateOnly.FromDateTime(DateTime.Today);
            var novos = new List<Funcionario>();
            var folgas = new Dictionary<Funcionario, string>();
            var numero = 0;

            foreach (var (emailAnalista, colaboradores) in Carteiras)
            {
                var analista = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == emailAnalista);
                if (analista == null) continue;

                foreach (var c in colaboradores)
                {
                    numero++;
                    // CPF fictício, único para cada colaborador de exemplo
                    var cpf = $"900.{numero:000}.{numero * 7 % 1000:000}-{numero % 100:00}";
                    if (await db.Funcionarios.AnyAsync(f => f.Cpf == cpf)) continue;

                    var partes = SemAcento(c.Nome).ToLower().Split(' ');
                    var funcionario = new Funcionario
                    {
                        Nome = c.Nome,
                        Cpf = cpf,
                        Email = $"{partes[0]}.{partes[^1]}@empresa.com.br",
                        Telefone = $"(71) 9{8000 + numero:0000}-{1000 + numero * 37 % 9000:0000}",
                        Genero = c.Genero,
                        Cargo = c.Cargo,
                        Area = c.Area,
                        TipoContrato = c.Contrato,
                        SalarioBase = c.Salario,
                        ValeTransporte = c.Vt,
                        ValeRefeicao = c.Vr,
                        DataContratacao = DateOnly.Parse(c.Admissao),
                        Cep = c.Cep,
                        Logradouro = c.Logradouro,
                        Cidade = c.Cidade,
                        Uf = "BA",
                        EhMae = c.Mae,
                        EhPai = c.Pai,
                        NotaDesempenho = c.Nota,
                        Ativo = true,
                        AnalistaId = analista.Id
                    };

                    novos.Add(funcionario);
                    folgas[funcionario] = c.Folga;
                }
            }

            if (novos.Count == 0) return;

            db.Funcionarios.AddRange(novos);
            await db.SaveChangesAsync();

            // Matrícula no padrão RH-ANO-0000 e escala 5x2 de cada um
            foreach (var f in novos)
            {
                f.Matricula = $"RH-{f.DataContratacao.Year}-{f.Id:D4}";
                db.EscalasTrabalho.Add(new EscalaTrabalho
                {
                    FuncionarioId = f.Id,
                    ModeloEscala = "5x2",
                    DataInicioVigencia = new DateOnly(2026, 12, 16),
                    DiasFolga = folgas[f]
                });
            }

            // Afastamentos de exemplo: um em andamento, um aguardando exame de retorno e um curto já encerrado
            AdicionarAtestado(db, novos, "Diego Araújo Barbosa", hoje.AddDays(-3), 10, "M54.5");
            AdicionarAtestado(db, novos, "Larissa Mendes Campos", hoje.AddDays(-20), 18, "S93.4");
            AdicionarAtestado(db, novos, "Leonardo Barros Queiroz", hoje.AddDays(-5), 2, "J11");

            await db.SaveChangesAsync();
        }

        // Mais 2 vagas abertas e 2 afastados por analista: um aguardando exame de retorno e um dentro do prazo.
        // Roda uma vez só: se alguma dessas vagas já existe, não cria de novo (nem o que a gestora excluiu).
        public static async Task CriarVagasEAfastamentosAsync(AppDbContext db)
        {
            var exemplos = new (string Email, string Cargo1, string Area1, string Cargo2, string Area2, bool Acima2, string Alerta, string NoPrazo)[]
            {
                ("mariana@rh.com", "Operador de Caixa", "Vendas", "Repositor de Mercadorias", "Estoque", false, "Juliana Santos Rocha", "Pedro Henrique Alves"),
                ("rodrigo@rh.com", "Conferente de Estoque", "Estoque", "Operador de Empilhadeira", "Estoque", false, "Patrícia Moreira Silva", "Thiago Rocha Monteiro"),
                ("ana@rh.com", "Promotor de Vendas", "Vendas", "Assistente de Recursos Humanos", "Recursos Humanos", false, "Eduardo Pires Cunha", "Tatiane Reis Fonseca"),
                ("joao@rh.com", "Analista de Dados", "Tecnologia", "Gerente de Tecnologia", "Tecnologia", true, "André Luiz Peixoto", "Priscila Amaral Souto")
            };

            var cargos = exemplos.SelectMany(e => new[] { e.Cargo1, e.Cargo2 }).ToList();
            if (await db.Vagas.AnyAsync(v => cargos.Contains(v.Cargo))) return;

            var hoje = DateOnly.FromDateTime(DateTime.Today);

            foreach (var e in exemplos)
            {
                var analista = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == e.Email);
                if (analista == null) continue;

                db.Vagas.AddRange(
                    new Vaga { Cargo = e.Cargo1, Area = e.Area1, Posicoes = 2, DataAbertura = hoje.AddDays(-6), AnalistaId = analista.Id },
                    new Vaga { Cargo = e.Cargo2, Area = e.Area2, Posicoes = 1, DataAbertura = hoje.AddDays(-3), AnalistaId = analista.Id, SalarioAcimaDoLimite = e.Acima2 });

                // Quem já tem atestado registrado fica como está
                var semAtestado = await db.Funcionarios
                    .Where(f => f.AnalistaId == analista.Id && f.Ativo && !db.Atestados.Any(a => a.FuncionarioId == f.Id))
                    .ToListAsync();

                AdicionarAtestado(db, semAtestado, e.Alerta, hoje.AddDays(-18), 16, "M51.1");
                AdicionarAtestado(db, semAtestado, e.NoPrazo, hoje.AddDays(-5), 45, "S82.6");
            }

            await db.SaveChangesAsync();
        }

        private static void AdicionarAtestado(AppDbContext db, List<Funcionario> novos, string nome, DateOnly inicio, int dias, string cid)
        {
            var funcionario = novos.FirstOrDefault(f => f.Nome == nome);
            if (funcionario == null) return;

            db.Atestados.Add(new Atestado
            {
                FuncionarioId = funcionario.Id,
                DataInicio = inicio,
                DiasAfastamento = dias,
                DataRetorno = inicio.AddDays(dias),
                Cid = cid,
                Status = "Validado",
                ExigeExameRetorno = dias >= 15,
                DataRegistro = DateTime.Now
            });
        }

        private static string SemAcento(string texto) =>
            new string(texto.Normalize(System.Text.NormalizationForm.FormD)
                .Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark)
                .ToArray());
    }
}

using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Sprint4RH.Models;

namespace Sprint4RH.Data
{
    public static class DbInitializer
    {
        public static async Task InicializarAsync(AppDbContext db)
        {
            // Cria ou atualiza as tabelas do banco conforme as migrations
            await db.Database.MigrateAsync();

            var senhaHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("123456")));

            // Usuária gestora: cria se não existir ou atualiza o nome se já existir
            var gestora = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == "gestor@rh.com");
            if (gestora == null)
            {
                db.Usuarios.Add(new Usuario
                {
                    Nome = "Telma Freitas",
                    Email = "gestor@rh.com",
                    SenhaHash = senhaHash,
                    Perfil = "Gestor"
                });
            }
            else if (gestora.Nome != "Telma Freitas")
            {
                gestora.Nome = "Telma Freitas";
            }

            // Analistas da equipe (são as mesmas dos cartões da tela de login)
            var analistas = new[]
            {
                ("Mariana Costa", "mariana@rh.com"),
                ("Rodrigo Lima", "rodrigo@rh.com"),
                ("Ana Ferreira", "ana@rh.com"),
                ("João Pereira", "joao@rh.com")
            };

            foreach (var (nome, email) in analistas)
            {
                if (!await db.Usuarios.AnyAsync(u => u.Email == email))
                {
                    db.Usuarios.Add(new Usuario { Nome = nome, Email = email, SenhaHash = senhaHash, Perfil = "Analista" });
                }
            }

            // O analista de exemplo antigo foi substituído pela equipe acima
            var analistaAntigo = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == "analista@rh.com");
            if (analistaAntigo != null)
                db.Usuarios.Remove(analistaAntigo);

            if (!await db.Funcionarios.AnyAsync())
            {
                db.Funcionarios.AddRange(
                    new Funcionario
                    {
                        Nome = "Carlos Eduardo Mendes",
                        Cpf = "123.456.789-00",
                        Email = "carlos.mendes@empresa.com",
                        Telefone = "(71) 99999-1111",
                        Genero = "Masculino",
                        Cargo = "Desenvolvedor Pleno",
                        Area = "Tecnologia",
                        TipoContrato = "CLT",
                        SalarioBase = 6500m,
                        ValeTransporte = 250m,
                        ValeRefeicao = 800m,
                        DataContratacao = new DateOnly(2024, 3, 10),
                        Cep = "40020-000",
                        Logradouro = "Praça Municipal",
                        Cidade = "Salvador",
                        Uf = "BA",
                        NotaDesempenho = 4.8
                    },
                    new Funcionario
                    {
                        Nome = "Fernanda Oliveira Costa",
                        Cpf = "987.654.321-11",
                        Email = "fernanda.costa@empresa.com",
                        Telefone = "(71) 98888-2222",
                        Genero = "Feminino",
                        Cargo = "Analista de DHO",
                        Area = "Recursos Humanos",
                        TipoContrato = "CLT",
                        SalarioBase = 4800m,
                        ValeTransporte = 220m,
                        ValeRefeicao = 800m,
                        DataContratacao = new DateOnly(2025, 1, 15),
                        Cep = "41650-010",
                        Logradouro = "Avenida Octávio Mangabeira",
                        Cidade = "Salvador",
                        Uf = "BA",
                        NotaDesempenho = 4.9
                    }
                );
            }

            // A escala 5x2 é política de jornada (aba Escala), não ação de endomarketing
            var acoesAntigas = await db.AcoesEndomarketing
                .Where(a => a.Titulo.StartsWith("Nova Jornada 5x2"))
                .ToListAsync();
            db.AcoesEndomarketing.RemoveRange(acoesAntigas);

            // Ações de endomarketing da empresa
            var acoes = new[]
            {
                new AcaoEndomarketing
                {
                    Titulo = "Dia das Mulheres",
                    Descricao = "Homenagem e presente para todas as colaboradoras, valorizando a presença feminina na empresa.",
                    Categoria = "Reconhecimento",
                    DataAcao = new DateTime(2027, 3, 8),
                    PublicoAlvo = "Mulheres",
                    CustoPorPessoa = 65m
                },
                new AcaoEndomarketing
                {
                    Titulo = "Dia das Mães",
                    Descricao = "Homenagem e presente para as colaboradoras que são mães.",
                    Categoria = "Reconhecimento",
                    DataAcao = new DateTime(2027, 5, 9),
                    PublicoAlvo = "Mães",
                    CustoPorPessoa = 90m
                },
                new AcaoEndomarketing
                {
                    Titulo = "Dia dos Pais",
                    Descricao = "Homenagem e presente para os colaboradores que são pais.",
                    Categoria = "Reconhecimento",
                    DataAcao = new DateTime(2027, 8, 8),
                    PublicoAlvo = "Pais",
                    CustoPorPessoa = 90m
                }
            };

            // Cria a ação se não existir; se já existir sem custo, completa público e custo
            foreach (var acao in acoes)
            {
                var existente = await db.AcoesEndomarketing.FirstOrDefaultAsync(a => a.Titulo == acao.Titulo);
                if (existente == null)
                {
                    db.AcoesEndomarketing.Add(acao);
                }
                else if (existente.CustoPorPessoa == 0)
                {
                    existente.PublicoAlvo = acao.PublicoAlvo;
                    existente.CustoPorPessoa = acao.CustoPorPessoa;
                }
            }

            await db.SaveChangesAsync();

            // Colaboradores antigos sem matrícula recebem uma no padrão RH-ANO-0000
            var semMatricula = await db.Funcionarios.Where(f => f.Matricula == "").ToListAsync();
            foreach (var funcionario in semMatricula)
            {
                funcionario.Matricula = $"RH-{funcionario.DataContratacao.Year}-{funcionario.Id:D4}";
            }

            if (semMatricula.Count > 0)
                await db.SaveChangesAsync();

            var equipe = await db.Usuarios
                .Where(u => u.Perfil == "Analista")
                .OrderBy(u => u.Id)
                .ToListAsync();

            if (equipe.Count == 0)
                return;

            // Colaboradores sem analista são distribuídos entre a equipe
            var semAnalista = await db.Funcionarios.Where(f => f.AnalistaId == null).OrderBy(f => f.Id).ToListAsync();
            for (var i = 0; i < semAnalista.Count; i++)
            {
                semAnalista[i].AnalistaId = equipe[i % equipe.Count].Id;
            }

            // Vagas de exemplo para o indicador "vagas x tempo de fechamento"
            if (!await db.Vagas.AnyAsync())
            {
                var hoje = DateOnly.FromDateTime(DateTime.Today);
                var vagasExemplo = new (string Cargo, string Area, int DiasAtras, int? DiasParaFechar)[]
                {
                    ("Vendedor", "Vendas", 40, 18),
                    ("Estoquista", "Estoque", 12, null),
                    ("Supervisor", "Vendas", 50, 35),
                    ("Auxiliar Administrativo", "Administrativo", 25, 10),
                    ("Líder de Equipe", "Estoque", 8, null),
                    ("Vendedor", "Vendas", 15, 9),
                    ("Auxiliar Administrativo", "Administrativo", 5, null),
                    ("Estoquista", "Estoque", 30, 21)
                };

                for (var i = 0; i < vagasExemplo.Length; i++)
                {
                    var v = vagasExemplo[i];
                    var abertura = hoje.AddDays(-v.DiasAtras);

                    db.Vagas.Add(new Vaga
                    {
                        Cargo = v.Cargo,
                        Area = v.Area,
                        Posicoes = 1,
                        DataAbertura = abertura,
                        DataFechamento = v.DiasParaFechar.HasValue ? abertura.AddDays(v.DiasParaFechar.Value) : null,
                        PosicoesPreenchidas = v.DiasParaFechar.HasValue ? 1 : 0,
                        Status = v.DiasParaFechar.HasValue ? "Fechada" : "Aberta",
                        AnalistaId = equipe[i % equipe.Count].Id
                    });
                }
            }

            await db.SaveChangesAsync();

            // Carteira de exemplo de cada analista (não duplica se já existir)
            await DadosExemplo.CriarAsync(db);
            await DadosExemplo.CriarVagasEAfastamentosAsync(db);
        }
    }
}
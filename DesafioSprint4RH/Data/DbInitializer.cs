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
            // await db.Database.MigrateAsync();    
            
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

            if (!await db.Usuarios.AnyAsync(u => u.Email == "analista@rh.com"))
            {
                db.Usuarios.Add(new Usuario
                {
                    Nome = "Lucas Santos (Analista RH)",
                    Email = "analista@rh.com",
                    SenhaHash = senhaHash,
                    Perfil = "Analista"
                });
            }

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
                    DataAcao = new DateTime(2027, 3, 8)
                },
                new AcaoEndomarketing
                {
                    Titulo = "Dia das Mães",
                    Descricao = "Homenagem e presente para as colaboradoras que são mães.",
                    Categoria = "Reconhecimento",
                    DataAcao = new DateTime(2027, 5, 9)
                },
                new AcaoEndomarketing
                {
                    Titulo = "Dia dos Pais",
                    Descricao = "Homenagem e presente para os colaboradores que são pais.",
                    Categoria = "Reconhecimento",
                    DataAcao = new DateTime(2027, 8, 8)
                }
            };

            foreach (var acao in acoes)
            {
                if (!await db.AcoesEndomarketing.AnyAsync(a => a.Titulo == acao.Titulo))
                    db.AcoesEndomarketing.Add(acao);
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
        }
    }
}
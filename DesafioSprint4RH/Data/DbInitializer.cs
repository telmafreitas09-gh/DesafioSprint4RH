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

            if (!await db.Usuarios.AnyAsync(u => u.Email == "gestor@rh.com"))
            {
                db.Usuarios.Add(new Usuario
                {
                    Nome = "Mariana Silva (Gestora RH)",
                    Email = "gestor@rh.com",
                    SenhaHash = senhaHash,
                    Perfil = "Gestor"
                });
            }

            if (!await db.Usuarios.AnyAsync(u => u.Email == "analista@rh.com"))
            {
                db.Usuarios.Add(new Usuario
                {
                    Nome = "Lucas Santos (Analista RH)",S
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

            if (!await db.AcoesEndomarketing.AnyAsync())
            {
                db.AcoesEndomarketing.Add(new AcaoEndomarketing
                {
                    Titulo = "Nova Jornada 5x2 — Qualidade de Vida",
                    Descricao = "A partir de 16/12/2026 passa a vigorar oficialmente a escala 5x2 com dois dias consecutivos de descanso para toda a equipe.",
                    Categoria = "Cultura",
                    DataAcao = new DateTime(2026, 12, 16),
                    PublicoAlvo = "Todos",
                    Ativa = true
                });
            }

            await db.SaveChangesAsync();
        }
    }
}
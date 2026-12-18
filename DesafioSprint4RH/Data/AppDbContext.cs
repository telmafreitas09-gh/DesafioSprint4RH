using Microsoft.EntityFrameworkCore;
using Sprint4RH.Models;

namespace Sprint4RH.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Funcionario> Funcionarios { get; set; }
        public DbSet<EscalaTrabalho> EscalasTrabalho { get; set; }
        public DbSet<AcaoEndomarketing> AcoesEndomarketing { get; set; }
        public DbSet<Atestado> Atestados { get; set; } 
    }
}
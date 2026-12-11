using DesafioSprint4RH.Entities;
using Microsoft.EntityFrameworkCore;

namespace DesafioSprint4RH.Data;

// Contexto de conexão com o banco de dados MySQL
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Colaborador> Colaboradores => Set<Colaborador>();
    public DbSet<IndicadorMeta> IndicadoresMetas => Set<IndicadorMeta>();
    public DbSet<EventoCalendarizado> EventosCalendarizados => Set<EventoCalendarizado>();
}
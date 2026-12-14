using DesafioSprint4RH.Data;
using DesafioSprint4RH.Entities;
using Microsoft.EntityFrameworkCore;

namespace DesafioSprint4RH.Repositories;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly AppDbContext _context;
    public UsuarioRepository(AppDbContext context) => _context = context;

    public async Task<bool> EmailExisteAsync(string email) =>
        await _context.Usuarios.AnyAsync(u => u.Email == email);

    public async Task<Usuario?> ObterPorEmailESenhaAsync(string email, string senhaHash) =>
        await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email && u.SenhaHash == senhaHash);

    public async Task AdicionarAsync(Usuario usuario)
    {
        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync();
    }
}

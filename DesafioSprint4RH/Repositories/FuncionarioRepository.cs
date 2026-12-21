using Microsoft.EntityFrameworkCore;
using Sprint4RH.Data;
using Sprint4RH.Models;

namespace Sprint4RH.Repositories
{
    public class FuncionarioRepository : IFuncionarioRepository
    {
        private readonly AppDbContext _context;

        public FuncionarioRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Funcionario>> ObterTodosAsync()
        {
            return await _context.Funcionarios
                .Include(f => f.Analista)
                .OrderBy(f => f.Nome)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IEnumerable<Funcionario>> ObterAtivosAsync()
        {
            return await _context.Funcionarios
                .Include(f => f.Analista)
                .Where(f => f.Ativo)
                .OrderBy(f => f.Nome)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<Funcionario?> ObterPorIdAsync(int id)
        {
            return await _context.Funcionarios
                .FirstOrDefaultAsync(f => f.Id == id);
        }

        public async Task<bool> CpfExisteAsync(string cpf)
        {
            return await _context.Funcionarios
                .AnyAsync(f => f.Cpf == cpf);
        }

        public async Task AdicionarAsync(Funcionario funcionario)
        {
            await _context.Funcionarios.AddAsync(funcionario);
            await _context.SaveChangesAsync();
        }

        public async Task AtualizarAsync(Funcionario funcionario)
        {
            _context.Funcionarios.Update(funcionario);
            await _context.SaveChangesAsync();
        }

        // Exclui o colaborador; escalas e atestados dele saem junto (exclusão em cascata no banco)
        public async Task RemoverAsync(Funcionario funcionario)
        {
            _context.Funcionarios.Remove(funcionario);
            await _context.SaveChangesAsync();
        }
    }
}

namespace DesafioSprint4RH.Entities;

public class Colaborador
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Genero { get; set; } = string.Empty;
    public string Setor { get; set; } = string.Empty;
    public DateTime DataNascimento { get; set; }
    public int UsuarioId { get; set; }
}
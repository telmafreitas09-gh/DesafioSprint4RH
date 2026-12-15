using DesafioSprint4RH.Entities;

namespace DesafioSprint4RH.Repositories;

public interface IPlanejamentoRepository
{
    Task AdicionarColaboradoresAsync(IEnumerable<Colaborador> colaboradores);
    Task<List<Colaborador>> ListarColaboradoresPorUsuarioAsync(int usuarioId);
    Task<List<Colaborador>> ListarTodosColaboradoresAsync();
    Task RemoverTodosColaboradoresUsuarioAsync(int usuarioId);

    Task AdicionarIndicadorAsync(IndicadorMeta indicador);
    Task<List<IndicadorMeta>> ListarIndicadoresPorUsuarioAsync(int usuarioId);
    Task<List<IndicadorMeta>> ListarTodosIndicadoresAsync();
    Task<IndicadorMeta?> ObterIndicadorPorIdAsync(int id);
    Task AtualizarIndicadorAsync(IndicadorMeta indicador);
    Task RemoverIndicadorAsync(IndicadorMeta indicador);

    Task SubstituirEventosUsuarioAsync(int usuarioId, IEnumerable<EventoCalendarizado> novosEventos);
    Task<List<EventoCalendarizado>> ListarEventosPorUsuarioAsync(int usuarioId);
    Task<List<EventoCalendarizado>> ListarTodosEventosAsync();

    Task<List<Usuario>> ListarTodosUsuariosAsync();
}
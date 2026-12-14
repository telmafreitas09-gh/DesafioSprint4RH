using DesafioSprint4RH.Entities;

namespace DesafioSprint4RH.Repositories;

public interface IPlanejamentoRepository
{
    Task AdicionarColaboradoresAsync(IEnumerable<Colaborador> colaboradores);
    Task<List<Colaborador>> ListarColaboradoresPorUsuarioAsync(int usuarioId);

    Task AdicionarIndicadorAsync(IndicadorMeta indicador);
    Task<List<IndicadorMeta>> ListarIndicadoresPorUsuarioAsync(int usuarioId);

    Task SubstituirEventosUsuarioAsync(int usuarioId, IEnumerable<EventoCalendarizado> novosEventos);
    Task<List<EventoCalendarizado>> ListarEventosPorUsuarioAsync(int usuarioId);
}
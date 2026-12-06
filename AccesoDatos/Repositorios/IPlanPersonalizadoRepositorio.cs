using Entidades;

namespace AccesoDatos.Repositorios
{
    public interface IPlanPersonalizadoRepositorio
    {
        Task<List<PlanPersonalizado>> ListarAsync(bool soloActivos = false);

        Task<PlanPersonalizado?> ObtenerDetalleAsync(int id);

        Task<PlanPersonalizado?> ObtenerAsync(int id);

        Task<PlanPersonalizado> CrearAsync(PlanPersonalizado plan);

        Task ActualizarAsync(PlanPersonalizado plan);

        Task EliminarAsync(PlanPersonalizado plan);

        Task<PlanDia?> ObtenerDiaAsync(int diaId);

        Task<PlanDia> CrearDiaAsync(PlanDia dia);

        Task ActualizarDiaAsync(PlanDia dia);

        Task EliminarDiaAsync(PlanDia dia);

        Task<PlanEjercicio?> ObtenerEjercicioAsync(int ejercicioId);

        Task<PlanEjercicio> CrearEjercicioAsync(PlanEjercicio ejercicio);

        Task ActualizarEjercicioAsync(PlanEjercicio ejercicio);

        Task EliminarEjercicioAsync(PlanEjercicio ejercicio);

        Task<PlanAsignacion?> ObtenerAsignacionAsync(int asignacionId);

        Task<PlanAsignacion?> ObtenerAsignacionActivaDeAtletaAsync(int atletaId);

        Task<List<PlanAsignacion>> ListarAsignacionesDePlanAsync(int planId);

        Task<PlanAsignacion> CrearAsignacionAsync(PlanAsignacion asignacion);

        Task ActualizarAsignacionAsync(PlanAsignacion asignacion);

        Task<List<RegistroCarga>> ListarRegistrosAsync(int atletaId, int? planEjercicioId, DateOnly? fecha);

        Task<RegistroCarga?> ObtenerRegistroAsync(int atletaId, int planEjercicioId, DateOnly fecha, int serie);

        Task<RegistroCarga> UpsertRegistroAsync(RegistroCarga registro);

        Task<List<AgendaEntrenamiento>> ListarAgendaAsync(int atletaId);

        Task ReemplazarAgendaAsync(int atletaId, IEnumerable<AgendaEntrenamiento> items);

        Task<List<EjercicioCache>> BuscarCacheAsync(string? q, int limite);

        Task UpsertCacheAsync(IEnumerable<EjercicioCache> ejercicios);

        Task<int> ContarDiasAsync(int planId);

        Task<int> ContarEjerciciosDeDiaAsync(int diaId);
    }
}

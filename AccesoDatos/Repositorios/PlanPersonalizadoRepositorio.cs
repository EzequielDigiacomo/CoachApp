using Entidades;
using Microsoft.EntityFrameworkCore;

namespace AccesoDatos.Repositorios
{
    public class PlanPersonalizadoRepositorio : IPlanPersonalizadoRepositorio
    {
        private readonly CoachDbContext _context;

        public PlanPersonalizadoRepositorio(CoachDbContext context)
        {
            _context = context;
        }

        public Task<List<PlanPersonalizado>> ListarAsync(bool soloActivos = false)
        {
            var consulta = _context.PlanesPersonalizados
                .AsNoTracking()
                .Include(p => p.Dias)
                .Include(p => p.Asignaciones)
                .AsQueryable();

            if (soloActivos)
            {
                consulta = consulta.Where(p => p.Activo);
            }

            return consulta
                .OrderByDescending(p => p.FechaCreacion)
                .ToListAsync();
        }

        public Task<PlanPersonalizado?> ObtenerDetalleAsync(int id) =>
            _context.PlanesPersonalizados
                .Include(p => p.Dias.OrderBy(d => d.Orden))
                    .ThenInclude(d => d.Ejercicios.OrderBy(e => e.Orden))
                .Include(p => p.Asignaciones)
                    .ThenInclude(a => a.Atleta)
                .FirstOrDefaultAsync(p => p.Id == id);

        public Task<PlanPersonalizado?> ObtenerAsync(int id) =>
            _context.PlanesPersonalizados.FirstOrDefaultAsync(p => p.Id == id);

        public async Task<PlanPersonalizado> CrearAsync(PlanPersonalizado plan)
        {
            _context.PlanesPersonalizados.Add(plan);
            await _context.SaveChangesAsync();
            return plan;
        }

        public async Task ActualizarAsync(PlanPersonalizado plan)
        {
            _context.PlanesPersonalizados.Update(plan);
            await _context.SaveChangesAsync();
        }

        public async Task EliminarAsync(PlanPersonalizado plan)
        {
            _context.PlanesPersonalizados.Remove(plan);
            await _context.SaveChangesAsync();
        }

        public Task<PlanDia?> ObtenerDiaAsync(int diaId) =>
            _context.PlanesDias
                .Include(d => d.Ejercicios)
                .Include(d => d.Plan)
                .FirstOrDefaultAsync(d => d.Id == diaId);

        public async Task<PlanDia> CrearDiaAsync(PlanDia dia)
        {
            _context.PlanesDias.Add(dia);
            await _context.SaveChangesAsync();
            return dia;
        }

        public async Task ActualizarDiaAsync(PlanDia dia)
        {
            _context.PlanesDias.Update(dia);
            await _context.SaveChangesAsync();
        }

        public async Task EliminarDiaAsync(PlanDia dia)
        {
            _context.PlanesDias.Remove(dia);
            await _context.SaveChangesAsync();
        }

        public Task<PlanEjercicio?> ObtenerEjercicioAsync(int ejercicioId) =>
            _context.PlanesEjercicios
                .Include(e => e.Dia)!
                    .ThenInclude(d => d!.Plan)
                .FirstOrDefaultAsync(e => e.Id == ejercicioId);

        public async Task<PlanEjercicio> CrearEjercicioAsync(PlanEjercicio ejercicio)
        {
            _context.PlanesEjercicios.Add(ejercicio);
            await _context.SaveChangesAsync();
            return ejercicio;
        }

        public async Task ActualizarEjercicioAsync(PlanEjercicio ejercicio)
        {
            _context.PlanesEjercicios.Update(ejercicio);
            await _context.SaveChangesAsync();
        }

        public async Task EliminarEjercicioAsync(PlanEjercicio ejercicio)
        {
            _context.PlanesEjercicios.Remove(ejercicio);
            await _context.SaveChangesAsync();
        }

        public Task<PlanAsignacion?> ObtenerAsignacionAsync(int asignacionId) =>
            _context.PlanesAsignaciones
                .Include(a => a.Plan)
                .Include(a => a.Atleta)
                .FirstOrDefaultAsync(a => a.Id == asignacionId);

        public Task<PlanAsignacion?> ObtenerAsignacionActivaDeAtletaAsync(int atletaId) =>
            _context.PlanesAsignaciones
                .Include(a => a.Plan)!
                    .ThenInclude(p => p!.Dias.OrderBy(d => d.Orden))
                        .ThenInclude(d => d.Ejercicios.OrderBy(e => e.Orden))
                .Include(a => a.Atleta)
                .Where(a => a.AtletaId == atletaId && a.Activa)
                .OrderByDescending(a => a.FechaAsignacion)
                .FirstOrDefaultAsync();

        public Task<List<PlanAsignacion>> ListarAsignacionesDePlanAsync(int planId) =>
            _context.PlanesAsignaciones
                .Include(a => a.Atleta)
                .Where(a => a.PlanPersonalizadoId == planId)
                .OrderByDescending(a => a.FechaAsignacion)
                .ToListAsync();

        public async Task<PlanAsignacion> CrearAsignacionAsync(PlanAsignacion asignacion)
        {
            _context.PlanesAsignaciones.Add(asignacion);
            await _context.SaveChangesAsync();
            return asignacion;
        }

        public async Task ActualizarAsignacionAsync(PlanAsignacion asignacion)
        {
            _context.PlanesAsignaciones.Update(asignacion);
            await _context.SaveChangesAsync();
        }

        public Task<List<RegistroCarga>> ListarRegistrosAsync(int atletaId, int? planEjercicioId, DateOnly? fecha)
        {
            var consulta = _context.RegistrosCarga
                .AsNoTracking()
                .Include(r => r.PlanEjercicio)
                .Where(r => r.AtletaId == atletaId);

            if (planEjercicioId is int ejercicioId)
            {
                consulta = consulta.Where(r => r.PlanEjercicioId == ejercicioId);
            }

            if (fecha is DateOnly dia)
            {
                consulta = consulta.Where(r => r.Fecha == dia);
            }

            return consulta
                .OrderByDescending(r => r.Fecha)
                .ThenBy(r => r.PlanEjercicioId)
                .ThenBy(r => r.Serie)
                .Take(500)
                .ToListAsync();
        }

        public Task<List<AgendaEntrenamiento>> ListarAgendaAsync(int atletaId) =>
            _context.AgendasEntrenamiento
                .AsNoTracking()
                .Where(a => a.AtletaId == atletaId)
                .OrderBy(a => a.DiaSemana)
                .ThenBy(a => a.Fecha)
                .ToListAsync();

        public async Task ReemplazarAgendaAsync(int atletaId, IEnumerable<AgendaEntrenamiento> items)
        {
            var existentes = await _context.AgendasEntrenamiento
                .Where(a => a.AtletaId == atletaId)
                .ToListAsync();
            _context.AgendasEntrenamiento.RemoveRange(existentes);
            _context.AgendasEntrenamiento.AddRange(items);
            await _context.SaveChangesAsync();
        }

        public Task<RegistroCarga?> ObtenerRegistroAsync(
            int atletaId, int planEjercicioId, DateOnly fecha, int serie) =>
            _context.RegistrosCarga.FirstOrDefaultAsync(r =>
                r.AtletaId == atletaId
                && r.PlanEjercicioId == planEjercicioId
                && r.Fecha == fecha
                && r.Serie == serie);

        public async Task<RegistroCarga> UpsertRegistroAsync(RegistroCarga registro)
        {
            var existente = await ObtenerRegistroAsync(
                registro.AtletaId, registro.PlanEjercicioId, registro.Fecha, registro.Serie);

            if (existente is null)
            {
                _context.RegistrosCarga.Add(registro);
                await _context.SaveChangesAsync();
                return registro;
            }

            existente.Kg = registro.Kg;
            existente.Reps = registro.Reps;
            existente.FechaRegistro = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return existente;
        }

        public Task<List<EjercicioCache>> BuscarCacheAsync(string? q, int limite)
        {
            var consulta = _context.EjerciciosCache.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var termino = q.Trim().ToLowerInvariant();
                consulta = consulta.Where(e =>
                    e.Nombre.ToLower().Contains(termino)
                    || (e.Musculos != null && e.Musculos.ToLower().Contains(termino))
                    || (e.Equipamiento != null && e.Equipamiento.ToLower().Contains(termino)));
            }

            return consulta
                .OrderBy(e => e.Nombre)
                .Take(Math.Clamp(limite, 1, 100))
                .ToListAsync();
        }

        public async Task UpsertCacheAsync(IEnumerable<EjercicioCache> ejercicios)
        {
            foreach (var item in ejercicios)
            {
                var existente = await _context.EjerciciosCache
                    .FirstOrDefaultAsync(e => e.ExternoId == item.ExternoId);

                if (existente is null)
                {
                    _context.EjerciciosCache.Add(item);
                }
                else
                {
                    existente.Nombre = item.Nombre;
                    existente.Categoria = item.Categoria;
                    existente.Musculos = item.Musculos;
                    existente.Equipamiento = item.Equipamiento;
                    existente.ImagenUrl = item.ImagenUrl;
                    existente.FechaCache = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
        }

        public Task<int> ContarDiasAsync(int planId) =>
            _context.PlanesDias.CountAsync(d => d.PlanPersonalizadoId == planId);

        public Task<int> ContarEjerciciosDeDiaAsync(int diaId) =>
            _context.PlanesEjercicios.CountAsync(e => e.PlanDiaId == diaId);
    }
}

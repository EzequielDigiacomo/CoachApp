using Entidades.DTOs;

namespace Entidades.Mapeos
{
    public static class PlanPersonalizadoMapeos
    {
        public static PlanPersonalizadoResumenDto ToResumenDto(this PlanPersonalizado plan) => new()
        {
            Id = plan.Id,
            Nombre = plan.Nombre,
            Notas = plan.Notas,
            Activo = plan.Activo,
            CantidadDias = plan.Dias?.Count ?? 0,
            CantidadAsignacionesActivas = plan.Asignaciones?.Count(a => a.Activa) ?? 0,
            FechaCreacion = plan.FechaCreacion
        };

        public static PlanPersonalizadoDetalleDto ToDetalleDto(this PlanPersonalizado plan) => new()
        {
            Id = plan.Id,
            Nombre = plan.Nombre,
            Notas = plan.Notas,
            Activo = plan.Activo,
            FechaCreacion = plan.FechaCreacion,
            Dias = (plan.Dias ?? Enumerable.Empty<PlanDia>())
                .OrderBy(d => d.Orden)
                .Select(ToDto)
                .ToList(),
            Asignaciones = (plan.Asignaciones ?? Enumerable.Empty<PlanAsignacion>())
                .OrderByDescending(a => a.FechaAsignacion)
                .Select(ToDto)
                .ToList()
        };

        public static PlanDiaDto ToDto(this PlanDia dia) => new()
        {
            Id = dia.Id,
            Orden = dia.Orden,
            Etiqueta = dia.Etiqueta,
            Ejercicios = (dia.Ejercicios ?? Enumerable.Empty<PlanEjercicio>())
                .OrderBy(e => e.Orden)
                .Select(ToDto)
                .ToList()
        };

        public static PlanEjercicioDto ToDto(this PlanEjercicio ejercicio) => new()
        {
            Id = ejercicio.Id,
            Orden = ejercicio.Orden,
            EjercicioExternoId = ejercicio.EjercicioExternoId,
            Nombre = ejercicio.Nombre,
            SeriesObjetivo = ejercicio.SeriesObjetivo,
            RepsObjetivo = ejercicio.RepsObjetivo,
            DescansoSegundos = ejercicio.DescansoSegundos,
            Notas = ejercicio.Notas
        };

        public static PlanAsignacionDto ToDto(this PlanAsignacion asignacion) => new()
        {
            Id = asignacion.Id,
            AtletaId = asignacion.AtletaId,
            NombreAtleta = asignacion.Atleta?.Nombre ?? string.Empty,
            ApellidoAtleta = asignacion.Atleta?.Apellido ?? string.Empty,
            FechaAsignacion = asignacion.FechaAsignacion,
            FechaFin = asignacion.FechaFin,
            Activa = asignacion.Activa
        };

        public static RegistroCargaDto ToDto(this RegistroCarga registro) => new()
        {
            Id = registro.Id,
            PlanEjercicioId = registro.PlanEjercicioId,
            NombreEjercicio = registro.PlanEjercicio?.Nombre ?? string.Empty,
            AtletaId = registro.AtletaId,
            Fecha = registro.Fecha,
            Serie = registro.Serie,
            Kg = registro.Kg,
            Reps = registro.Reps,
            FechaRegistro = registro.FechaRegistro
        };

        public static EjercicioCatalogoDto ToDto(this EjercicioCache cache) => new()
        {
            Id = cache.ExternoId,
            Nombre = cache.Nombre,
            Categoria = cache.Categoria,
            CategoriaId = null,
            Musculos = cache.Musculos,
            Equipamiento = cache.Equipamiento,
            ImagenUrl = cache.ImagenUrl,
            VideoUrl = null
        };
    }
}

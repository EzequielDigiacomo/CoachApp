using System.ComponentModel.DataAnnotations;

namespace Entidades.DTOs
{
    public class PlanPersonalizadoResumenDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Notas { get; set; }
        public bool Activo { get; set; }
        public int CantidadDias { get; set; }
        public int CantidadAsignacionesActivas { get; set; }
        public DateTime FechaCreacion { get; set; }
    }

    public class PlanPersonalizadoDetalleDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Notas { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public List<PlanDiaDto> Dias { get; set; } = new();
        public List<PlanAsignacionDto> Asignaciones { get; set; } = new();
    }

    public class PlanDiaDto
    {
        public int Id { get; set; }
        public int Orden { get; set; }
        public string Etiqueta { get; set; } = string.Empty;
        public List<PlanEjercicioDto> Ejercicios { get; set; } = new();
    }

    public class PlanEjercicioDto
    {
        public int Id { get; set; }
        public int Orden { get; set; }
        public string? EjercicioExternoId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string SeriesObjetivo { get; set; } = "3";
        public string? RepsObjetivo { get; set; }
        public int? DescansoSegundos { get; set; }
        public string? Notas { get; set; }
    }

    public class PlanAsignacionDto
    {
        public int Id { get; set; }
        public int AtletaId { get; set; }
        public string NombreAtleta { get; set; } = string.Empty;
        public string ApellidoAtleta { get; set; } = string.Empty;
        public DateTime FechaAsignacion { get; set; }
        public DateTime? FechaFin { get; set; }
        public bool Activa { get; set; }
    }

    public class CrearPlanPersonalizadoRequest
    {
        [Required, MaxLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Notas { get; set; }
    }

    public class ActualizarPlanPersonalizadoRequest
    {
        [Required, MaxLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Notas { get; set; }

        public bool Activo { get; set; } = true;
    }

    public class CrearPlanDiaRequest
    {
        [Required, MaxLength(80)]
        public string Etiqueta { get; set; } = string.Empty;

        public int? Orden { get; set; }
    }

    public class ActualizarPlanDiaRequest
    {
        [Required, MaxLength(80)]
        public string Etiqueta { get; set; } = string.Empty;

        public int Orden { get; set; }
    }

    public class CrearPlanEjercicioRequest
    {
        [MaxLength(64)]
        public string? EjercicioExternoId { get; set; }

        [Required, MaxLength(200)]
        public string Nombre { get; set; } = string.Empty;

        [Required, MaxLength(80)]
        public string SeriesObjetivo { get; set; } = "3";

        [MaxLength(40)]
        public string? RepsObjetivo { get; set; }

        public int? DescansoSegundos { get; set; }

        [MaxLength(500)]
        public string? Notas { get; set; }

        public int? Orden { get; set; }
    }

    public class ActualizarPlanEjercicioRequest
    {
        [MaxLength(64)]
        public string? EjercicioExternoId { get; set; }

        [Required, MaxLength(200)]
        public string Nombre { get; set; } = string.Empty;

        [Required, MaxLength(80)]
        public string SeriesObjetivo { get; set; } = "3";

        [MaxLength(40)]
        public string? RepsObjetivo { get; set; }

        public int? DescansoSegundos { get; set; }

        [MaxLength(500)]
        public string? Notas { get; set; }

        public int Orden { get; set; }
    }

    public class AsignarPlanRequest
    {
        public int AtletaId { get; set; }
    }

    public class RegistroCargaDto
    {
        public int Id { get; set; }
        public int PlanEjercicioId { get; set; }
        public string NombreEjercicio { get; set; } = string.Empty;
        public int AtletaId { get; set; }
        public DateOnly Fecha { get; set; }
        public int Serie { get; set; }
        public decimal Kg { get; set; }
        public int? Reps { get; set; }
        public DateTime FechaRegistro { get; set; }
    }

    public class AgendaEntrenamientoDto
    {
        public int AtletaId { get; set; }
        public List<byte> DiasSemana { get; set; } = new();
        public List<DateOnly> FechasExtra { get; set; } = new();
        public List<DateOnly> FechasExcluidas { get; set; } = new();
    }

    public class GuardarAgendaRequest
    {
        public List<byte> DiasSemana { get; set; } = new();
        public List<DateOnly> FechasExtra { get; set; } = new();
        public List<DateOnly> FechasExcluidas { get; set; } = new();
    }

    public class AgendaFechasDto
    {
        public List<DateOnly> Fechas { get; set; } = new();
    }

    public class CrearRegistroCargaRequest
    {
        public int PlanEjercicioId { get; set; }

        public DateOnly Fecha { get; set; }

        [Range(1, 50)]
        public int Serie { get; set; }

        [Range(0, 2000)]
        public decimal Kg { get; set; }

        [Range(0, 500)]
        public int? Reps { get; set; }
    }

    public class EjercicioCatalogoDto
    {
        public string Id { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Categoria { get; set; }
        /// <summary>Id de body part en ExerciseDB (ej. CHEST). Nullable si viene de otra fuente.</summary>
        public string? CategoriaId { get; set; }
        public string? Musculos { get; set; }
        public string? Equipamiento { get; set; }
        public string? ImagenUrl { get; set; }
        /// <summary>MP4 de demostración (ExerciseDB V2).</summary>
        public string? VideoUrl { get; set; }
    }

    /// <summary>Grupo muscular / body part (Pecho, Espalda, etc.).</summary>
    public class GrupoMuscularDto
    {
        /// <summary>Clave para filtrar (ej. Chest / CHEST).</summary>
        public string Id { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string NombreOriginal { get; set; } = string.Empty;
    }

    /// <summary>Plan activo del atleta autenticado, con días y ejercicios.</summary>
    public class MiPlanPersonalizadoDto
    {
        public int AsignacionId { get; set; }
        public int PlanId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Notas { get; set; }
        public DateTime FechaAsignacion { get; set; }
        public List<PlanDiaDto> Dias { get; set; } = new();
    }
}

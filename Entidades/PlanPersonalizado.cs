using System.ComponentModel.DataAnnotations;

namespace Entidades
{
    /// <summary>Plan de entrenamiento personalizado (módulo gym) creado por un entrenador.</summary>
    public class PlanPersonalizado
    {
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Notas { get; set; }

        public bool Activo { get; set; } = true;

        public int CreadoPorUsuarioId { get; set; }

        public Usuario? CreadoPor { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        public ICollection<PlanDia> Dias { get; set; } = new List<PlanDia>();

        public ICollection<PlanAsignacion> Asignaciones { get; set; } = new List<PlanAsignacion>();
    }
}

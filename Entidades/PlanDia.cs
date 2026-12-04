using System.ComponentModel.DataAnnotations;

namespace Entidades
{
    /// <summary>Día dentro de un plan personalizado (ej. Día A / Día 1).</summary>
    public class PlanDia
    {
        public int Id { get; set; }

        public int PlanPersonalizadoId { get; set; }

        public PlanPersonalizado? Plan { get; set; }

        public int Orden { get; set; }

        [Required, MaxLength(80)]
        public string Etiqueta { get; set; } = string.Empty;

        public ICollection<PlanEjercicio> Ejercicios { get; set; } = new List<PlanEjercicio>();
    }
}

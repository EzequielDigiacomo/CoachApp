using System.ComponentModel.DataAnnotations;

namespace Entidades
{
    /// <summary>Ejercicio de un día del plan. Guarda snapshot del catálogo externo.</summary>
    public class PlanEjercicio
    {
        public int Id { get; set; }

        public int PlanDiaId { get; set; }

        public PlanDia? Dia { get; set; }

        public int Orden { get; set; }

        /// <summary>Id en wger (u otro catálogo). Nullable si se cargó a mano.</summary>
        [MaxLength(64)]
        public string? EjercicioExternoId { get; set; }

        [Required, MaxLength(200)]
        public string Nombre { get; set; } = string.Empty;

        /// <summary>Texto libre: "3", "80 90 100", "serie1 80 serie2 90", etc.</summary>
        [Required, MaxLength(80)]
        public string SeriesObjetivo { get; set; } = "3";

        /// <summary>Texto libre: "10", "8-12", etc.</summary>
        [MaxLength(40)]
        public string? RepsObjetivo { get; set; }

        public int? DescansoSegundos { get; set; }

        [MaxLength(500)]
        public string? Notas { get; set; }

        public ICollection<RegistroCarga> Registros { get; set; } = new List<RegistroCarga>();
    }
}

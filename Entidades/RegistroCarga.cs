namespace Entidades
{
    /// <summary>Kg/reps que el atleta registró sobre un ejercicio del plan.</summary>
    public class RegistroCarga
    {
        public int Id { get; set; }

        public int PlanEjercicioId { get; set; }

        public PlanEjercicio? PlanEjercicio { get; set; }

        public int AtletaId { get; set; }

        public Atleta? Atleta { get; set; }

        public DateOnly Fecha { get; set; }

        /// <summary>Número de serie (1-based).</summary>
        public int Serie { get; set; }

        public decimal Kg { get; set; }

        public int? Reps { get; set; }

        public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
    }
}

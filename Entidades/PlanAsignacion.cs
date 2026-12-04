namespace Entidades
{
    /// <summary>Asigna un plan personalizado a un atleta.</summary>
    public class PlanAsignacion
    {
        public int Id { get; set; }

        public int PlanPersonalizadoId { get; set; }

        public PlanPersonalizado? Plan { get; set; }

        public int AtletaId { get; set; }

        public Atleta? Atleta { get; set; }

        public DateTime FechaAsignacion { get; set; } = DateTime.UtcNow;

        public DateTime? FechaFin { get; set; }

        public bool Activa { get; set; } = true;
    }
}

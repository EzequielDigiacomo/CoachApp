namespace Entidades
{
    /// <summary>
    /// Día de entrenamiento programado para un alumno (módulo personalizado).
    /// O bien un día de la semana recurrente, o una fecha suelta (extra o exclusión).
    /// </summary>
    public class AgendaEntrenamiento
    {
        public int Id { get; set; }

        public int AtletaId { get; set; }

        public Atleta? Atleta { get; set; }

        /// <summary>0 = domingo … 6 = sábado. Null si es fecha suelta.</summary>
        public byte? DiaSemana { get; set; }

        /// <summary>Fecha concreta (extra o exclusión). Null si es patrón semanal.</summary>
        public DateOnly? Fecha { get; set; }

        /// <summary>Si true y hay Fecha, ese día se excluye del patrón semanal.</summary>
        public bool EsExclusion { get; set; }
    }
}

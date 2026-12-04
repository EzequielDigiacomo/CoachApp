using System.ComponentModel.DataAnnotations;

namespace Entidades
{
    /// <summary>Copia local de un ejercicio del catálogo wger.</summary>
    public class EjercicioCache
    {
        public int Id { get; set; }

        [Required, MaxLength(64)]
        public string ExternoId { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string Nombre { get; set; } = string.Empty;

        [MaxLength(80)]
        public string? Categoria { get; set; }

        [MaxLength(300)]
        public string? Musculos { get; set; }

        [MaxLength(200)]
        public string? Equipamiento { get; set; }

        [MaxLength(500)]
        public string? ImagenUrl { get; set; }

        public DateTime FechaCache { get; set; } = DateTime.UtcNow;
    }
}

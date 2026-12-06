using System.ComponentModel.DataAnnotations;
using Entidades.Enums;

namespace Entidades
{
    /// <summary>
    /// Atleta que entrena con el coach.
    /// </summary>
    public class Atleta
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Apellido { get; set; } = string.Empty;

        public DateOnly FechaNacimiento { get; set; }

        [MaxLength(150)]
        public string? Club { get; set; }

        [MaxLength(150), EmailAddress]
        public string? Email { get; set; }

        [Required, MaxLength(20)]
        public string Dni { get; set; } = string.Empty;

        [MaxLength(30)]
        public string? Telefono { get; set; }

        /// <summary>
        /// Color de identificacion en la UI (#RRGGBB). Null = sin color asignado.
        /// </summary>
        [MaxLength(7)]
        public string? Color { get; set; }

        /// <summary>
        /// 1 = Entrenamiento Deportivo, 2 = Entrenamientos Personalizados.
        /// </summary>
        public ModuloApp Modulo { get; set; } = ModuloApp.EntrenamientoDeportivo;

        public bool Activo { get; set; } = true;

        public DateTime FechaAlta { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Cuestionario de ingreso (PAR-Q / anamnesis) en JSON.
        /// Puede quedar incompleto y el alumno igual se guarda.
        /// </summary>
        public string? CuestionarioJson { get; set; }

        /// <summary>True cuando el entrenador marco el cuestionario como completo.</summary>
        public bool CuestionarioCompleto { get; set; }

        /// <summary>Entrenamientos en los que participa el atleta (relacion N:N).</summary>
        public ICollection<EntrenamientoAtleta> Entrenamientos { get; set; } = new List<EntrenamientoAtleta>();

        /// <summary>Anotaciones asociadas al atleta.</summary>
        public ICollection<Anotacion> Anotaciones { get; set; } = new List<Anotacion>();
    }
}

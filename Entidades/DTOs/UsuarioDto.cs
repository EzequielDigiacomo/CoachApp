using Entidades.Enums;

namespace Entidades.DTOs
{
    /// <summary>Datos publicos de un usuario (sin el hash de la contrasena).</summary>
    public class UsuarioDto
    {
        public int Id { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public RolUsuario Rol { get; set; }
        public ModuloApp Modulo { get; set; }
        public int? AtletaId { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? UltimoAcceso { get; set; }
    }
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Entidades.Enums;

namespace Controladores.Seguridad
{
    /// <summary>Lee del token quien esta llamando y si es atleta o staff.</summary>
    public static class Identidad
    {
        public const string ClaimAtletaId = "atletaId";
        public const string ClaimModulo = "modulo";

        public const string RolesStaff =
            nameof(RolUsuario.SuperAdmin) + "," + nameof(RolUsuario.Entrenador);

        public static int? UsuarioId(ClaimsPrincipal usuario)
        {
            var valor = usuario.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? usuario.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? usuario.FindFirstValue("nameid");

            return int.TryParse(valor, out var id) ? id : null;
        }

        public static bool EsAtleta(ClaimsPrincipal usuario) =>
            usuario.IsInRole(nameof(RolUsuario.Atleta));

        public static bool EsStaff(ClaimsPrincipal usuario) =>
            usuario.IsInRole(nameof(RolUsuario.SuperAdmin))
            || usuario.IsInRole(nameof(RolUsuario.Entrenador));

        public static bool EsSuperAdmin(ClaimsPrincipal usuario) =>
            usuario.IsInRole(nameof(RolUsuario.SuperAdmin));

        public static int? AtletaId(ClaimsPrincipal usuario)
        {
            var valor = usuario.FindFirstValue(ClaimAtletaId);
            return int.TryParse(valor, out var id) ? id : null;
        }

        public static ModuloApp? Modulo(ClaimsPrincipal usuario)
        {
            var valor = usuario.FindFirstValue(ClaimModulo);
            if (string.IsNullOrWhiteSpace(valor))
            {
                return null;
            }

            if (Enum.TryParse<ModuloApp>(valor, ignoreCase: true, out var modulo))
            {
                return modulo;
            }

            if (int.TryParse(valor, out var numero) && Enum.IsDefined(typeof(ModuloApp), numero))
            {
                return (ModuloApp)numero;
            }

            return null;
        }

        /// <summary>
        /// SuperAdmin siempre; el resto solo si su claim de módulo coincide.
        /// </summary>
        public static bool PuedeAccederModulo(ClaimsPrincipal usuario, ModuloApp requerido)
        {
            if (EsSuperAdmin(usuario))
            {
                return true;
            }

            return Modulo(usuario) == requerido;
        }
    }
}

using Entidades.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Controladores.Seguridad
{
    /// <summary>
    /// SuperAdmin siempre pasa; el resto solo si su módulo coincide.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class RequiereModuloAttribute : Attribute, IAuthorizationFilter
    {
        private readonly ModuloApp _modulo;

        public RequiereModuloAttribute(ModuloApp modulo)
        {
            _modulo = modulo;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            if (!Identidad.PuedeAccederModulo(context.HttpContext.User, _modulo))
            {
                context.Result = new ForbidResult();
            }
        }
    }
}

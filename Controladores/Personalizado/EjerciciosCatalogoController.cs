using AccesoDatos.Repositorios;
using Controladores.Integraciones;
using Controladores.Seguridad;
using Entidades;
using Entidades.DTOs;
using Entidades.Enums;
using Entidades.Mapeos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace Controladores.Personalizado
{
    [ApiController]
    [Route("api/personalizado/ejercicios")]
    [Authorize]
    public class EjerciciosCatalogoController : ControllerBase
    {
        private readonly IPlanPersonalizadoRepositorio _planes;
        private readonly IWgerCliente _wger;
        private readonly IMemoryCache _cache;

        public EjerciciosCatalogoController(
            IPlanPersonalizadoRepositorio planes,
            IWgerCliente wger,
            IMemoryCache cache)
        {
            _planes = planes;
            _wger = wger;
            _cache = cache;
        }

        /// <summary>Busca ejercicios en cache local; si no hay, consulta wger y cachea.</summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<EjercicioCatalogoDto>>> Buscar(
            [FromQuery] string? q,
            CancellationToken cancellationToken)
        {
            if (!Identidad.PuedeAccederModulo(User, ModuloApp.EntrenamientosPersonalizados))
            {
                return Forbid();
            }

            var termino = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
            var locales = await _planes.BuscarCacheAsync(termino, 40);
            if (locales.Count > 0 && (termino is null || locales.Count >= 5))
            {
                return Ok(locales.Select(e => e.ToDto()));
            }

            var claveMemoria = $"wger:{termino?.ToLowerInvariant() ?? "*"}";
            if (_cache.TryGetValue(claveMemoria, out List<EjercicioCatalogoDto>? memorizados)
                && memorizados is { Count: > 0 })
            {
                return Ok(memorizados);
            }

            var remotos = await _wger.BuscarAsync(termino, cancellationToken);
            if (remotos.Count > 0)
            {
                await _planes.UpsertCacheAsync(remotos.Select(r => new EjercicioCache
                {
                    ExternoId = r.Id,
                    Nombre = r.Nombre,
                    Categoria = r.Categoria,
                    Musculos = r.Musculos,
                    Equipamiento = r.Equipamiento,
                    ImagenUrl = r.ImagenUrl,
                    FechaCache = DateTime.UtcNow
                }));

                _cache.Set(claveMemoria, remotos.ToList(), TimeSpan.FromHours(6));
                return Ok(remotos);
            }

            return Ok(locales.Select(e => e.ToDto()));
        }
    }
}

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

        /// <summary>Grupos musculares (categorías wger) en español.</summary>
        [HttpGet("grupos")]
        public async Task<ActionResult<IEnumerable<GrupoMuscularDto>>> ListarGrupos(
            CancellationToken cancellationToken)
        {
            if (!Identidad.PuedeAccederModulo(User, ModuloApp.EntrenamientosPersonalizados))
            {
                return Forbid();
            }

            const string clave = "wger:grupos";
            if (_cache.TryGetValue(clave, out List<GrupoMuscularDto>? memorizados)
                && memorizados is { Count: > 0 })
            {
                return Ok(memorizados);
            }

            var grupos = (await _wger.ListarGruposAsync(cancellationToken)).ToList();
            if (grupos.Count > 0)
            {
                _cache.Set(clave, grupos, TimeSpan.FromHours(24));
            }

            return Ok(grupos);
        }

        /// <summary>
        /// Busca ejercicios. Si viene <paramref name="grupo"/>, filtra por categoría muscular.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<EjercicioCatalogoDto>>> Buscar(
            [FromQuery] string? q,
            [FromQuery] int? grupo,
            CancellationToken cancellationToken)
        {
            if (!Identidad.PuedeAccederModulo(User, ModuloApp.EntrenamientosPersonalizados))
            {
                return Forbid();
            }

            var termino = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

            // Sin filtro de grupo: cache local alcanza para búsqueda por nombre.
            if (grupo is null)
            {
                var locales = await _planes.BuscarCacheAsync(termino, 40);
                if (locales.Count > 0 && (termino is null || locales.Count >= 5))
                {
                    return Ok(locales.Select(e => e.ToDto()));
                }
            }

            // v2: incluye thumbnails + enrichment de exerciseimage.
            var claveMemoria = $"wger:v2:g{grupo?.ToString() ?? "*"}:{termino?.ToLowerInvariant() ?? "*"}";
            if (_cache.TryGetValue(claveMemoria, out List<EjercicioCatalogoDto>? memorizados)
                && memorizados is { Count: > 0 })
            {
                return Ok(memorizados);
            }

            var remotos = await _wger.BuscarAsync(termino, grupo, cancellationToken);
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

            if (grupo is null)
            {
                var locales = await _planes.BuscarCacheAsync(termino, 40);
                return Ok(locales.Select(e => e.ToDto()));
            }

            return Ok(Array.Empty<EjercicioCatalogoDto>());
        }
    }
}

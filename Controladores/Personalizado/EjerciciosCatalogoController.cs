using Controladores.Integraciones;
using Controladores.Seguridad;
using Entidades.DTOs;
using Entidades.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace Controladores.Personalizado
{
    [ApiController]
    [Route("api/personalizado/ejercicios")]
    [Authorize]
    public class EjerciciosCatalogoController : ControllerBase
    {
        private readonly IExerciseDbCliente _exerciseDb;
        private readonly IMemoryCache _cache;

        public EjerciciosCatalogoController(
            IExerciseDbCliente exerciseDb,
            IMemoryCache cache)
        {
            _exerciseDb = exerciseDb;
            _cache = cache;
        }

        /// <summary>Grupos musculares (body parts ExerciseDB V2).</summary>
        [HttpGet("grupos")]
        public async Task<ActionResult<IEnumerable<GrupoMuscularDto>>> ListarGrupos(
            CancellationToken cancellationToken)
        {
            if (!Identidad.PuedeAccederModulo(User, ModuloApp.EntrenamientosPersonalizados))
            {
                return Forbid();
            }

            if (!_exerciseDb.EstaConfigurado)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    mensaje = "Falta configurar ExerciseDb:RapidApiKey (User Secrets o variables de entorno)."
                });
            }

            const string clave = "edb:v2:grupos";
            if (_cache.TryGetValue(clave, out List<GrupoMuscularDto>? memorizados)
                && memorizados is { Count: > 0 })
            {
                return Ok(memorizados);
            }

            var grupos = (await _exerciseDb.ListarGruposAsync(cancellationToken)).ToList();
            if (grupos.Count > 0)
            {
                // Cache corta: AscendAPI pide fetch en vivo; solo amortiguamos ráfagas UI.
                _cache.Set(clave, grupos, TimeSpan.FromMinutes(30));
            }

            return Ok(grupos);
        }

        /// <summary>
        /// Busca ejercicios en ExerciseDB V2.
        /// <paramref name="grupo"/> = body part (ej. Chest).
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<EjercicioCatalogoDto>>> Buscar(
            [FromQuery] string? q,
            [FromQuery] string? grupo,
            CancellationToken cancellationToken)
        {
            if (!Identidad.PuedeAccederModulo(User, ModuloApp.EntrenamientosPersonalizados))
            {
                return Forbid();
            }

            if (!_exerciseDb.EstaConfigurado)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    mensaje = "Falta configurar ExerciseDb:RapidApiKey (User Secrets o variables de entorno)."
                });
            }

            var termino = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
            var bodyPart = string.IsNullOrWhiteSpace(grupo) ? null : grupo.Trim();

            var claveMemoria =
                $"edb:v2:g{bodyPart?.ToLowerInvariant() ?? "*"}:{termino?.ToLowerInvariant() ?? "*"}";
            if (_cache.TryGetValue(claveMemoria, out List<EjercicioCatalogoDto>? memorizados)
                && memorizados is { Count: > 0 })
            {
                return Ok(memorizados);
            }

            var remotos = (await _exerciseDb.BuscarAsync(termino, bodyPart, cancellationToken))
                .ToList();
            if (remotos.Count > 0)
            {
                _cache.Set(claveMemoria, remotos, TimeSpan.FromMinutes(15));
            }

            return Ok(remotos);
        }
    }
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AccesoDatos.Repositorios;
using Controladores.Contratos;
using Controladores.Integraciones;
using Controladores.Seguridad;
using Entidades.DTOs;
using Entidades.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Controladores
{
    /// <summary>
    /// Vincula la cuenta de Garmin del entrenador y trae las actividades
    /// del dia de sus amigos para la sesion.
    /// </summary>
    [ApiController]
    [Route("api/garmin")]
    [Authorize]
    [RequiereModulo(ModuloApp.EntrenamientoDeportivo)]
    [EnableRateLimiting("integraciones")]
    public class GarminController : ControllerBase, IGarminController
    {
        private readonly IGarminServicio _garmin;
        private readonly IAtletaRepositorio _atletas;

        public GarminController(IGarminServicio garmin, IAtletaRepositorio atletas)
        {
            _garmin = garmin;
            _atletas = atletas;
        }

        /// <summary>Dice si el entrenador ya vinculo Garmin.</summary>
        [HttpGet("estado")]
        public async Task<ActionResult<EstadoGarminDto>> Estado()
        {
            var usuarioId = UsuarioActualId();
            if (usuarioId is null)
            {
                return Unauthorized();
            }

            return Ok(await _garmin.EstadoAsync(usuarioId.Value));
        }

        /// <summary>Abre sesion en Garmin y guarda los tokens, no la contrasena.</summary>
        [HttpPost("vincular")]
        public async Task<ActionResult<EstadoGarminDto>> Vincular([FromBody] VincularGarminRequest request)
        {
            if (Identidad.EsAtleta(User))
            {
                return Forbid();
            }

            var usuarioId = UsuarioActualId();
            if (usuarioId is null)
            {
                return Unauthorized();
            }

            try
            {
                var estado = await _garmin.VincularAsync(
                    usuarioId.Value,
                    request.Usuario,
                    request.Password,
                    HttpContext.RequestAborted);

                return Ok(estado);
            }
            catch (GarminExcepcion ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Olvida la sesion de Garmin de este entrenador.</summary>
        [HttpDelete]
        public async Task<IActionResult> Desvincular()
        {
            if (Identidad.EsAtleta(User))
            {
                return Forbid();
            }

            var usuarioId = UsuarioActualId();
            if (usuarioId is null)
            {
                return Unauthorized();
            }

            await _garmin.DesvincularAsync(usuarioId.Value);
            return NoContent();
        }

        /// <summary>
        /// Actividades de los amigos en la semana o el mes que contiene la fecha.
        /// Una consulta por amigo, para no pedir el historial completo.
        /// </summary>
        [HttpGet("calendario")]
        public async Task<ActionResult<CalendarioGarminDto>> Calendario([FromQuery] DateOnly? desde, [FromQuery] bool mes = false)
        {
            var usuarioId = UsuarioActualId();
            if (usuarioId is null)
            {
                return Unauthorized();
            }

            string? soloNombre = null;
            string? soloApellido = null;
            if (Identidad.EsAtleta(User))
            {
                var atletaId = Identidad.AtletaId(User);
                if (atletaId is null)
                {
                    return Forbid();
                }

                var atleta = await _atletas.ObtenerPorIdAsync(atletaId.Value);
                if (atleta is null)
                {
                    return Forbid();
                }

                soloNombre = atleta.Nombre;
                soloApellido = atleta.Apellido;
            }

            try
            {
                var semana = await _garmin.CalendarioAsync(
                    usuarioId.Value,
                    desde ?? DateOnly.FromDateTime(DateTime.Today),
                    mes,
                    HttpContext.RequestAborted,
                    soloNombre,
                    soloApellido);

                return Ok(semana);
            }
            catch (GarminExcepcion ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Lee las actividades de los amigos en la fecha de la sesion
        /// y las asocia a los atletas que se llaman igual.
        /// </summary>
        [HttpPost("sesiones/{entrenamientoId:int}")]
        public async Task<ActionResult<SincronizacionGarminDto>> Sincronizar(int entrenamientoId)
        {
            if (Identidad.EsAtleta(User))
            {
                return Forbid();
            }

            var usuarioId = UsuarioActualId();
            if (usuarioId is null)
            {
                return Unauthorized();
            }

            try
            {
                var resultado = await _garmin.SincronizarAsync(
                    usuarioId.Value,
                    entrenamientoId,
                    HttpContext.RequestAborted);

                if (resultado is null)
                {
                    return NotFound(new { mensaje = "Entrenamiento no encontrado." });
                }

                return Ok(resultado);
            }
            catch (GarminExcepcion ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Lista las actividades del dia por atleta, con sus series, sin guardar.
        /// </summary>
        [HttpPost("sesiones/{entrenamientoId:int}/preview")]
        public async Task<ActionResult<PreviewGarminDto>> Preview(int entrenamientoId)
        {
            if (Identidad.EsAtleta(User))
            {
                return Forbid();
            }

            var usuarioId = UsuarioActualId();
            if (usuarioId is null)
            {
                return Unauthorized();
            }

            try
            {
                var resultado = await _garmin.PreviewAsync(
                    usuarioId.Value,
                    entrenamientoId,
                    HttpContext.RequestAborted);

                if (resultado is null)
                {
                    return NotFound(new { mensaje = "Entrenamiento no encontrado." });
                }

                return Ok(resultado);
            }
            catch (GarminExcepcion ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Importa las actividades y series elegidas en el preview.
        /// </summary>
        [HttpPost("sesiones/{entrenamientoId:int}/importar")]
        public async Task<ActionResult<SincronizacionGarminDto>> Importar(
            int entrenamientoId,
            [FromBody] ImportarGarminRequest request)
        {
            if (Identidad.EsAtleta(User))
            {
                return Forbid();
            }

            var usuarioId = UsuarioActualId();
            if (usuarioId is null)
            {
                return Unauthorized();
            }

            try
            {
                var resultado = await _garmin.ImportarAsync(
                    usuarioId.Value,
                    entrenamientoId,
                    request,
                    HttpContext.RequestAborted);

                if (resultado is null)
                {
                    return NotFound(new { mensaje = "Entrenamiento no encontrado." });
                }

                return Ok(resultado);
            }
            catch (GarminExcepcion ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        private int? UsuarioActualId()
        {
            var valor = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? User.FindFirstValue("nameid");

            return int.TryParse(valor, out var id) ? id : null;
        }
    }
}

using AccesoDatos.Repositorios;
using Controladores.Seguridad;
using Entidades;
using Entidades.DTOs;
using Entidades.Enums;
using Entidades.Mapeos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Controladores.Personalizado
{
    [ApiController]
    [Route("api/personalizado/cargas")]
    [Authorize]
    public class RegistrosCargaController : ControllerBase
    {
        private readonly IPlanPersonalizadoRepositorio _planes;

        public RegistrosCargaController(IPlanPersonalizadoRepositorio planes)
        {
            _planes = planes;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<RegistroCargaDto>>> Listar(
            [FromQuery] int? planEjercicioId,
            [FromQuery] DateOnly? fecha,
            [FromQuery] int? atletaId)
        {
            if (!Identidad.PuedeAccederModulo(User, ModuloApp.EntrenamientosPersonalizados))
            {
                return Forbid();
            }

            int objetivoAtleta;
            if (Identidad.EsAtleta(User))
            {
                var propio = Identidad.AtletaId(User);
                if (propio is null)
                {
                    return Unauthorized();
                }

                objetivoAtleta = propio.Value;
            }
            else if (Identidad.EsStaff(User) && atletaId is int id)
            {
                objetivoAtleta = id;
            }
            else
            {
                return BadRequest(new { mensaje = "Indicá el atleta." });
            }

            var registros = await _planes.ListarRegistrosAsync(objetivoAtleta, planEjercicioId, fecha);
            return Ok(registros.Select(r => r.ToDto()));
        }

        [HttpPost]
        public async Task<ActionResult<RegistroCargaDto>> Registrar(
            [FromBody] CrearRegistroCargaRequest request)
        {
            if (!Identidad.PuedeAccederModulo(User, ModuloApp.EntrenamientosPersonalizados))
            {
                return Forbid();
            }

            if (!Identidad.EsAtleta(User))
            {
                return BadRequest(new { mensaje = "Solo el atleta puede cargar kg." });
            }

            var atletaId = Identidad.AtletaId(User);
            if (atletaId is null)
            {
                return Unauthorized();
            }

            var ejercicio = await _planes.ObtenerEjercicioAsync(request.PlanEjercicioId);
            if (ejercicio?.Dia?.Plan is null)
            {
                return NotFound(new { mensaje = "Ejercicio no encontrado." });
            }

            var asignacion = await _planes.ObtenerAsignacionActivaDeAtletaAsync(atletaId.Value);
            if (asignacion is null || asignacion.PlanPersonalizadoId != ejercicio.Dia.PlanPersonalizadoId)
            {
                return Forbid();
            }

            var registro = new RegistroCarga
            {
                PlanEjercicioId = request.PlanEjercicioId,
                AtletaId = atletaId.Value,
                Fecha = request.Fecha,
                Serie = request.Serie,
                Kg = request.Kg,
                Reps = request.Reps,
                FechaRegistro = DateTime.UtcNow
            };

            var guardado = await _planes.UpsertRegistroAsync(registro);
            return Ok(guardado.ToDto());
        }
    }
}

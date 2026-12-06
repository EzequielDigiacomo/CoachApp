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
    [Route("api/personalizado/planes")]
    [Authorize]
    public class PlanesPersonalizadosController : ControllerBase
    {
        private readonly IPlanPersonalizadoRepositorio _planes;
        private readonly IAtletaRepositorio _atletas;

        public PlanesPersonalizadosController(
            IPlanPersonalizadoRepositorio planes,
            IAtletaRepositorio atletas)
        {
            _planes = planes;
            _atletas = atletas;
        }

        [HttpGet]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<IEnumerable<PlanPersonalizadoResumenDto>>> Listar()
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var planes = await _planes.ListarAsync();
            return Ok(planes.Select(p => p.ToResumenDto()));
        }

        [HttpGet("mio")]
        public async Task<ActionResult<MiPlanPersonalizadoDto>> MiPlan()
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            if (!Identidad.EsAtleta(User))
            {
                return BadRequest(new { mensaje = "Solo los atletas tienen un plan asignado." });
            }

            var atletaId = Identidad.AtletaId(User);
            if (atletaId is null)
            {
                return Unauthorized();
            }

            var asignacion = await _planes.ObtenerAsignacionActivaDeAtletaAsync(atletaId.Value);
            if (asignacion?.Plan is null)
            {
                return NotFound(new { mensaje = "No tenés un plan asignado." });
            }

            return Ok(new MiPlanPersonalizadoDto
            {
                AsignacionId = asignacion.Id,
                PlanId = asignacion.Plan.Id,
                Nombre = asignacion.Plan.Nombre,
                Notas = asignacion.Plan.Notas,
                FechaAsignacion = asignacion.FechaAsignacion,
                Dias = asignacion.Plan.Dias
                    .OrderBy(d => d.Orden)
                    .Select(d => d.ToDto())
                    .ToList()
            });
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<PlanPersonalizadoDetalleDto>> Obtener(int id)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var plan = await _planes.ObtenerDetalleAsync(id);
            if (plan is null)
            {
                return NotFound(new { mensaje = "Plan no encontrado." });
            }

            if (Identidad.EsAtleta(User))
            {
                var atletaId = Identidad.AtletaId(User);
                if (atletaId is null
                    || !plan.Asignaciones.Any(a => a.Activa && a.AtletaId == atletaId.Value))
                {
                    return Forbid();
                }
            }

            return Ok(plan.ToDetalleDto());
        }

        [HttpPost]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<PlanPersonalizadoDetalleDto>> Crear(
            [FromBody] CrearPlanPersonalizadoRequest request)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var usuarioId = Identidad.UsuarioId(User);
            if (usuarioId is null)
            {
                return Unauthorized();
            }

            var plan = new PlanPersonalizado
            {
                Nombre = request.Nombre.Trim(),
                Notas = string.IsNullOrWhiteSpace(request.Notas) ? null : request.Notas.Trim(),
                Activo = true,
                CreadoPorUsuarioId = usuarioId.Value,
                FechaCreacion = DateTime.UtcNow
            };

            await _planes.CrearAsync(plan);
            var detalle = await _planes.ObtenerDetalleAsync(plan.Id);
            return CreatedAtAction(nameof(Obtener), new { id = plan.Id }, detalle!.ToDetalleDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<PlanPersonalizadoDetalleDto>> Actualizar(
            int id, [FromBody] ActualizarPlanPersonalizadoRequest request)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var plan = await _planes.ObtenerAsync(id);
            if (plan is null)
            {
                return NotFound(new { mensaje = "Plan no encontrado." });
            }

            plan.Nombre = request.Nombre.Trim();
            plan.Notas = string.IsNullOrWhiteSpace(request.Notas) ? null : request.Notas.Trim();
            plan.Activo = request.Activo;
            await _planes.ActualizarAsync(plan);

            var detalle = await _planes.ObtenerDetalleAsync(id);
            return Ok(detalle!.ToDetalleDto());
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<IActionResult> Eliminar(int id)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var plan = await _planes.ObtenerAsync(id);
            if (plan is null)
            {
                return NotFound(new { mensaje = "Plan no encontrado." });
            }

            await _planes.EliminarAsync(plan);
            return NoContent();
        }

        [HttpPost("{planId:int}/dias")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<PlanDiaDto>> CrearDia(
            int planId, [FromBody] CrearPlanDiaRequest request)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var plan = await _planes.ObtenerAsync(planId);
            if (plan is null)
            {
                return NotFound(new { mensaje = "Plan no encontrado." });
            }

            var orden = request.Orden
                ?? await _planes.ContarDiasAsync(planId) + 1;

            var dia = new PlanDia
            {
                PlanPersonalizadoId = planId,
                Etiqueta = request.Etiqueta.Trim(),
                Orden = orden
            };

            await _planes.CrearDiaAsync(dia);
            return Ok(dia.ToDto());
        }

        [HttpPut("dias/{diaId:int}")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<PlanDiaDto>> ActualizarDia(
            int diaId, [FromBody] ActualizarPlanDiaRequest request)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var dia = await _planes.ObtenerDiaAsync(diaId);
            if (dia is null)
            {
                return NotFound(new { mensaje = "Día no encontrado." });
            }

            dia.Etiqueta = request.Etiqueta.Trim();
            dia.Orden = request.Orden;
            await _planes.ActualizarDiaAsync(dia);
            return Ok(dia.ToDto());
        }

        [HttpDelete("dias/{diaId:int}")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<IActionResult> EliminarDia(int diaId)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var dia = await _planes.ObtenerDiaAsync(diaId);
            if (dia is null)
            {
                return NotFound(new { mensaje = "Día no encontrado." });
            }

            await _planes.EliminarDiaAsync(dia);
            return NoContent();
        }

        [HttpPost("dias/{diaId:int}/ejercicios")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<PlanEjercicioDto>> CrearEjercicio(
            int diaId, [FromBody] CrearPlanEjercicioRequest request)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var dia = await _planes.ObtenerDiaAsync(diaId);
            if (dia is null)
            {
                return NotFound(new { mensaje = "Día no encontrado." });
            }

            var orden = request.Orden
                ?? await _planes.ContarEjerciciosDeDiaAsync(diaId) + 1;

            var ejercicio = new PlanEjercicio
            {
                PlanDiaId = diaId,
                Orden = orden,
                EjercicioExternoId = string.IsNullOrWhiteSpace(request.EjercicioExternoId)
                    ? null
                    : request.EjercicioExternoId.Trim(),
                Nombre = request.Nombre.Trim(),
                SeriesObjetivo = string.IsNullOrWhiteSpace(request.SeriesObjetivo)
                    ? "3"
                    : request.SeriesObjetivo.Trim(),
                RepsObjetivo = string.IsNullOrWhiteSpace(request.RepsObjetivo)
                    ? null
                    : request.RepsObjetivo.Trim(),
                DescansoSegundos = request.DescansoSegundos,
                Notas = string.IsNullOrWhiteSpace(request.Notas) ? null : request.Notas.Trim()
            };

            await _planes.CrearEjercicioAsync(ejercicio);
            return Ok(ejercicio.ToDto());
        }

        [HttpPut("ejercicios/{ejercicioId:int}")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<PlanEjercicioDto>> ActualizarEjercicio(
            int ejercicioId, [FromBody] ActualizarPlanEjercicioRequest request)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var ejercicio = await _planes.ObtenerEjercicioAsync(ejercicioId);
            if (ejercicio is null)
            {
                return NotFound(new { mensaje = "Ejercicio no encontrado." });
            }

            ejercicio.EjercicioExternoId = string.IsNullOrWhiteSpace(request.EjercicioExternoId)
                ? null
                : request.EjercicioExternoId.Trim();
            ejercicio.Nombre = request.Nombre.Trim();
            ejercicio.SeriesObjetivo = string.IsNullOrWhiteSpace(request.SeriesObjetivo)
                ? "3"
                : request.SeriesObjetivo.Trim();
            ejercicio.RepsObjetivo = string.IsNullOrWhiteSpace(request.RepsObjetivo)
                ? null
                : request.RepsObjetivo.Trim();
            ejercicio.DescansoSegundos = request.DescansoSegundos;
            ejercicio.Notas = string.IsNullOrWhiteSpace(request.Notas) ? null : request.Notas.Trim();
            ejercicio.Orden = request.Orden;

            await _planes.ActualizarEjercicioAsync(ejercicio);
            return Ok(ejercicio.ToDto());
        }

        [HttpDelete("ejercicios/{ejercicioId:int}")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<IActionResult> EliminarEjercicio(int ejercicioId)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var ejercicio = await _planes.ObtenerEjercicioAsync(ejercicioId);
            if (ejercicio is null)
            {
                return NotFound(new { mensaje = "Ejercicio no encontrado." });
            }

            await _planes.EliminarEjercicioAsync(ejercicio);
            return NoContent();
        }

        [HttpPost("{planId:int}/asignaciones")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<PlanAsignacionDto>> Asignar(
            int planId, [FromBody] AsignarPlanRequest request)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var plan = await _planes.ObtenerAsync(planId);
            if (plan is null)
            {
                return NotFound(new { mensaje = "Plan no encontrado." });
            }

            var atleta = await _atletas.ObtenerPorIdAsync(request.AtletaId);
            if (atleta is null || !atleta.Activo ||
                atleta.Modulo != ModuloApp.EntrenamientosPersonalizados)
            {
                return NotFound(new { mensaje = "Atleta no encontrado." });
            }

            var activa = await _planes.ObtenerAsignacionActivaDeAtletaAsync(request.AtletaId);
            if (activa is not null)
            {
                activa.Activa = false;
                activa.FechaFin = DateTime.UtcNow;
                await _planes.ActualizarAsignacionAsync(activa);
            }

            var asignacion = new PlanAsignacion
            {
                PlanPersonalizadoId = planId,
                AtletaId = request.AtletaId,
                FechaAsignacion = DateTime.UtcNow,
                Activa = true
            };

            await _planes.CrearAsignacionAsync(asignacion);
            var creada = await _planes.ObtenerAsignacionAsync(asignacion.Id);
            return Ok(creada!.ToDto());
        }

        [HttpPost("asignaciones/{asignacionId:int}/desactivar")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<PlanAsignacionDto>> DesactivarAsignacion(int asignacionId)
        {
            if (!PuedePersonalizado())
            {
                return Forbid();
            }

            var asignacion = await _planes.ObtenerAsignacionAsync(asignacionId);
            if (asignacion is null)
            {
                return NotFound(new { mensaje = "Asignación no encontrada." });
            }

            asignacion.Activa = false;
            asignacion.FechaFin = DateTime.UtcNow;
            await _planes.ActualizarAsignacionAsync(asignacion);
            return Ok(asignacion.ToDto());
        }

        private bool PuedePersonalizado() =>
            Identidad.PuedeAccederModulo(User, ModuloApp.EntrenamientosPersonalizados);
    }
}

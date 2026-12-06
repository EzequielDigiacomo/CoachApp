using AccesoDatos.Repositorios;
using Controladores.Seguridad;
using Entidades;
using Entidades.DTOs;
using Entidades.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Controladores.Personalizado
{
    [ApiController]
    [Route("api/personalizado/agenda")]
    [Authorize]
    public class AgendaEntrenamientoController : ControllerBase
    {
        private readonly IPlanPersonalizadoRepositorio _planes;
        private readonly IAtletaRepositorio _atletas;

        public AgendaEntrenamientoController(
            IPlanPersonalizadoRepositorio planes,
            IAtletaRepositorio atletas)
        {
            _planes = planes;
            _atletas = atletas;
        }

        [HttpGet("mia")]
        public async Task<ActionResult<AgendaFechasDto>> Mia(
            [FromQuery] DateOnly desde,
            [FromQuery] DateOnly hasta)
        {
            if (!Identidad.PuedeAccederModulo(User, ModuloApp.EntrenamientosPersonalizados))
            {
                return Forbid();
            }

            var atletaId = Identidad.AtletaId(User);
            if (atletaId is null)
            {
                return Unauthorized();
            }

            if (hasta < desde || (hasta.DayNumber - desde.DayNumber) > 93)
            {
                return BadRequest(new { mensaje = "Rango de fechas inválido (máx. 3 meses)." });
            }

            var agenda = await _planes.ListarAgendaAsync(atletaId.Value);
            return Ok(new AgendaFechasDto { Fechas = Expandir(agenda, desde, hasta) });
        }

        [HttpGet("{atletaId:int}")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<AgendaEntrenamientoDto>> Obtener(int atletaId)
        {
            if (!Identidad.PuedeAccederModulo(User, ModuloApp.EntrenamientosPersonalizados))
            {
                return Forbid();
            }

            var atleta = await _atletas.ObtenerPorIdAsync(atletaId);
            if (atleta is null || atleta.Modulo != ModuloApp.EntrenamientosPersonalizados)
            {
                return NotFound(new { mensaje = "Alumno no encontrado." });
            }

            return Ok(await ArmarDto(atletaId));
        }

        [HttpPut("{atletaId:int}")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<AgendaEntrenamientoDto>> Guardar(
            int atletaId, [FromBody] GuardarAgendaRequest request)
        {
            if (!Identidad.PuedeAccederModulo(User, ModuloApp.EntrenamientosPersonalizados))
            {
                return Forbid();
            }

            var atleta = await _atletas.ObtenerPorIdAsync(atletaId);
            if (atleta is null || atleta.Modulo != ModuloApp.EntrenamientosPersonalizados)
            {
                return NotFound(new { mensaje = "Alumno no encontrado." });
            }

            var diasSemana = (request.DiasSemana ?? [])
                .Where(d => d <= 6)
                .Distinct()
                .ToList();
            var extras = (request.FechasExtra ?? []).Distinct().ToList();
            var excluidas = (request.FechasExcluidas ?? []).Distinct().ToList();
            excluidas = excluidas.Where(f => !extras.Contains(f)).ToList();

            var items = new List<AgendaEntrenamiento>();
            foreach (var d in diasSemana)
            {
                items.Add(new AgendaEntrenamiento
                {
                    AtletaId = atletaId,
                    DiaSemana = d,
                    Fecha = null,
                    EsExclusion = false
                });
            }

            foreach (var f in extras)
            {
                items.Add(new AgendaEntrenamiento
                {
                    AtletaId = atletaId,
                    DiaSemana = null,
                    Fecha = f,
                    EsExclusion = false
                });
            }

            foreach (var f in excluidas)
            {
                items.Add(new AgendaEntrenamiento
                {
                    AtletaId = atletaId,
                    DiaSemana = null,
                    Fecha = f,
                    EsExclusion = true
                });
            }

            await _planes.ReemplazarAgendaAsync(atletaId, items);
            return Ok(await ArmarDto(atletaId));
        }

        private async Task<AgendaEntrenamientoDto> ArmarDto(int atletaId)
        {
            var filas = await _planes.ListarAgendaAsync(atletaId);
            return new AgendaEntrenamientoDto
            {
                AtletaId = atletaId,
                DiasSemana = filas
                    .Where(a => a.DiaSemana is not null)
                    .Select(a => a.DiaSemana!.Value)
                    .OrderBy(d => d)
                    .ToList(),
                FechasExtra = filas
                    .Where(a => a.Fecha is not null && !a.EsExclusion)
                    .Select(a => a.Fecha!.Value)
                    .OrderBy(f => f)
                    .ToList(),
                FechasExcluidas = filas
                    .Where(a => a.Fecha is not null && a.EsExclusion)
                    .Select(a => a.Fecha!.Value)
                    .OrderBy(f => f)
                    .ToList()
            };
        }

        /// <summary>Expande patrón semanal + extras − exclusiones en un rango.</summary>
        internal static List<DateOnly> Expandir(
            IReadOnlyList<AgendaEntrenamiento> agenda, DateOnly desde, DateOnly hasta)
        {
            var dias = agenda
                .Where(a => a.DiaSemana is not null)
                .Select(a => (int)a.DiaSemana!.Value)
                .ToHashSet();
            var extras = agenda
                .Where(a => a.Fecha is not null && !a.EsExclusion)
                .Select(a => a.Fecha!.Value)
                .ToHashSet();
            var excluidas = agenda
                .Where(a => a.Fecha is not null && a.EsExclusion)
                .Select(a => a.Fecha!.Value)
                .ToHashSet();

            var resultado = new HashSet<DateOnly>();
            for (var d = desde; d <= hasta; d = d.AddDays(1))
            {
                var dow = (byte)d.DayOfWeek; // Sunday=0 … Saturday=6
                if (dias.Contains(dow) && !excluidas.Contains(d))
                {
                    resultado.Add(d);
                }
            }

            foreach (var f in extras)
            {
                if (f >= desde && f <= hasta && !excluidas.Contains(f))
                {
                    resultado.Add(f);
                }
            }

            return resultado.OrderBy(f => f).ToList();
        }
    }
}

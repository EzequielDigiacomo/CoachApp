using AccesoDatos.Repositorios;
using Controladores.Contratos;
using Controladores.Seguridad;
using Entidades;
using Entidades.DTOs;
using Entidades.Enums;
using Entidades.Mapeos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Controladores
{
    /// <summary>
    /// Carga y administracion de sesiones de entrenamiento, y la asistencia
    /// de los atletas asignados. Requiere estar autenticado.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [RequiereModulo(ModuloApp.EntrenamientoDeportivo)]
    public class EntrenamientosController : ControllerBase, IEntrenamientosController
    {
        private readonly IEntrenamientoRepositorio _entrenamientoRepositorio;

        public EntrenamientosController(IEntrenamientoRepositorio entrenamientoRepositorio)
        {
            _entrenamientoRepositorio = entrenamientoRepositorio;
        }

        /// <summary>
        /// Lista sesiones paginadas. El atleta solo ve las suyas (filtro en SQL).
        /// Headers: X-Total-Count, X-Page, X-Page-Size.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<EntrenamientoDto>>> Listar(
            [FromQuery] DateOnly? desde,
            [FromQuery] DateOnly? hasta,
            [FromQuery] Turno? turno,
            [FromQuery] int? sesion,
            [FromQuery] int? pagina,
            [FromQuery] int? tamano)
        {
            int? atletaId = null;
            if (Identidad.EsAtleta(User))
            {
                atletaId = Identidad.AtletaId(User);
                if (atletaId is null)
                {
                    PaginacionRespuesta.Exponer(this, new ResultadoPaginado<Entrenamiento>([], 0, 1, 0));
                    return Ok(Array.Empty<EntrenamientoDto>());
                }
            }

            var paginaResultado = await _entrenamientoRepositorio.ObtenerAsync(
                desde, hasta, turno, sesion, atletaId, pagina, tamano);
            PaginacionRespuesta.Exponer(this, paginaResultado);

            // En el listado no hacen falta los atletas de cada sesion.
            var dtos = paginaResultado.Items
                .Select(e => e.ToDto())
                .Select(dto =>
                {
                    dto.Atletas = [];
                    return dto;
                });

            return Ok(dtos);
        }

        /// <summary>Devuelve una sesion con los atletas asignados y su asistencia.</summary>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<EntrenamientoDto>> ObtenerPorId(int id)
        {
            var entrenamiento = await _entrenamientoRepositorio.ObtenerPorIdAsync(id);
            if (entrenamiento is null)
            {
                return NotFound(new { mensaje = "Entrenamiento no encontrado." });
            }

            if (Identidad.EsAtleta(User))
            {
                var propio = Identidad.AtletaId(User);
                if (propio is null || entrenamiento.Atletas.All(a => a.AtletaId != propio))
                {
                    return NotFound(new { mensaje = "Entrenamiento no encontrado." });
                }

                return Ok(SoloElAtleta(entrenamiento.ToDto(), propio.Value));
            }

            return Ok(entrenamiento.ToDto());
        }

        /// <summary>Crea una sesion de entrenamiento, con atletas opcionales.</summary>
        [HttpPost]
        public async Task<ActionResult<EntrenamientoDto>> Crear([FromBody] CrearEntrenamientoRequest request)
        {
            if (SoloStaff() is { } rechazo)
            {
                return rechazo;
            }

            if (await _entrenamientoRepositorio.ExisteSlotAsync(request.Fecha, request.Turno, request.Sesion))
            {
                return Conflict(new { mensaje = MensajeSlotOcupado });
            }

            var entrenamiento = new Entrenamiento
            {
                Fecha = request.Fecha,
                Turno = request.Turno,
                Sesion = request.Sesion,
                Tipo = request.Tipo,
                Descripcion = Limpiar(request.Descripcion),
                Club = Limpiar(request.Club),
                FechaCreacion = DateTime.UtcNow
            };

            await _entrenamientoRepositorio.CrearAsync(entrenamiento);

            if (request.AtletaIds.Count > 0)
            {
                var validos = await _entrenamientoRepositorio.FiltrarAtletasValidosAsync(request.AtletaIds);

                if (validos.Count > 0)
                {
                    await _entrenamientoRepositorio.AgregarAtletasAsync(entrenamiento, validos);
                }
            }

            var creado = await _entrenamientoRepositorio.ObtenerPorIdAsync(entrenamiento.Id);

            return CreatedAtAction(nameof(ObtenerPorId), new { id = entrenamiento.Id }, creado!.ToDto());
        }

        /// <summary>Modifica el dia, turno, sesion o descripcion de una sesion.</summary>
        [HttpPut("{id:int}")]
        public async Task<ActionResult<EntrenamientoDto>> Actualizar(int id, [FromBody] ActualizarEntrenamientoRequest request)
        {
            if (SoloStaff() is { } rechazo)
            {
                return rechazo;
            }

            var entrenamiento = await _entrenamientoRepositorio.ObtenerPorIdAsync(id);
            if (entrenamiento is null)
            {
                return NotFound(new { mensaje = "Entrenamiento no encontrado." });
            }

            if (await _entrenamientoRepositorio.ExisteSlotAsync(request.Fecha, request.Turno, request.Sesion, excluirId: id))
            {
                return Conflict(new { mensaje = MensajeSlotOcupado });
            }

            entrenamiento.Fecha = request.Fecha;
            entrenamiento.Turno = request.Turno;
            entrenamiento.Sesion = request.Sesion;
            entrenamiento.Tipo = request.Tipo;
            entrenamiento.Descripcion = Limpiar(request.Descripcion);
            entrenamiento.Club = Limpiar(request.Club);

            await _entrenamientoRepositorio.ActualizarAsync(entrenamiento);

            return Ok(entrenamiento.ToDto());
        }

        /// <summary>
        /// Elimina la sesion. Es una baja fisica: se borran tambien los vinculos
        /// con los atletas, pero no los atletas.
        /// </summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            if (SoloStaff() is { } rechazo)
            {
                return rechazo;
            }

            var entrenamiento = await _entrenamientoRepositorio.ObtenerPorIdAsync(id);
            if (entrenamiento is null)
            {
                return NotFound(new { mensaje = "Entrenamiento no encontrado." });
            }

            await _entrenamientoRepositorio.EliminarAsync(entrenamiento);

            return NoContent();
        }

        /// <summary>Suma atletas a la sesion. Los ya asignados se saltean.</summary>
        [HttpPost("{id:int}/atletas")]
        public async Task<ActionResult<EntrenamientoDto>> AgregarAtletas(int id, [FromBody] AsignarAtletasRequest request)
        {
            if (SoloStaff() is { } rechazo)
            {
                return rechazo;
            }

            var entrenamiento = await _entrenamientoRepositorio.ObtenerPorIdAsync(id);
            if (entrenamiento is null)
            {
                return NotFound(new { mensaje = "Entrenamiento no encontrado." });
            }

            if (request.AtletaIds.Count == 0)
            {
                return BadRequest(new { mensaje = "Hay que indicar al menos un atleta." });
            }

            var validos = await _entrenamientoRepositorio.FiltrarAtletasValidosAsync(request.AtletaIds);

            if (validos.Count == 0)
            {
                return BadRequest(new { mensaje = "Ninguno de los atletas indicados existe o esta activo." });
            }

            await _entrenamientoRepositorio.AgregarAtletasAsync(entrenamiento, validos);

            var actualizado = await _entrenamientoRepositorio.ObtenerPorIdAsync(id);

            return Ok(actualizado!.ToDto());
        }

        /// <summary>Quita un atleta de la sesion.</summary>
        [HttpDelete("{id:int}/atletas/{atletaId:int}")]
        public async Task<ActionResult<EntrenamientoDto>> QuitarAtleta(int id, int atletaId)
        {
            if (SoloStaff() is { } rechazo)
            {
                return rechazo;
            }

            var entrenamiento = await _entrenamientoRepositorio.ObtenerPorIdAsync(id);
            if (entrenamiento is null)
            {
                return NotFound(new { mensaje = "Entrenamiento no encontrado." });
            }

            var quitado = await _entrenamientoRepositorio.QuitarAtletaAsync(id, atletaId);
            if (!quitado)
            {
                return NotFound(new { mensaje = "El atleta no esta asignado a esta sesion." });
            }

            var actualizado = await _entrenamientoRepositorio.ObtenerPorIdAsync(id);

            return Ok(actualizado!.ToDto());
        }

        /// <summary>
        /// Marca la asistencia de un atleta. Asistio en null deja la marca vacia.
        /// </summary>
        [HttpPatch("{id:int}/asistencia")]
        public async Task<ActionResult<EntrenamientoDto>> MarcarAsistencia(int id, [FromBody] MarcarAsistenciaRequest request)
        {
            if (SoloStaff() is { } rechazo)
            {
                return rechazo;
            }

            var entrenamiento = await _entrenamientoRepositorio.ObtenerPorIdAsync(id);
            if (entrenamiento is null)
            {
                return NotFound(new { mensaje = "Entrenamiento no encontrado." });
            }

            var marcado = await _entrenamientoRepositorio.MarcarAsistenciaAsync(id, request.AtletaId, request.Asistio);
            if (!marcado)
            {
                return NotFound(new { mensaje = "El atleta no esta asignado a esta sesion." });
            }

            var actualizado = await _entrenamientoRepositorio.ObtenerPorIdAsync(id);
            var dto = actualizado!.ToDto();
            if (Identidad.EsAtleta(User) && Identidad.AtletaId(User) is int propio)
            {
                dto = SoloElAtleta(dto, propio);
            }

            return Ok(dto);
        }

        /// <summary>
        /// Sesiones del atleta con asistencia marcada, de la mas nueva a la
        /// mas vieja. Presente y ausente entran aunque no haya trabajos.
        /// </summary>
        [HttpGet("/api/atletas/{atletaId:int}/sesiones")]
        public async Task<ActionResult<IEnumerable<SesionHistorialDto>>> HistorialAsistencia(int atletaId)
        {
            if (Identidad.EsAtleta(User) && Identidad.AtletaId(User) != atletaId)
            {
                return Forbid();
            }

            var vinculos = await _entrenamientoRepositorio.ObtenerHistorialAsistenciaAsync(atletaId);

            return Ok(vinculos.Select(vinculo => new SesionHistorialDto
            {
                EntrenamientoId = vinculo.EntrenamientoId,
                Fecha = vinculo.Entrenamiento.Fecha,
                Turno = vinculo.Entrenamiento.Turno,
                Sesion = vinculo.Entrenamiento.Sesion,
                Tipo = vinculo.Entrenamiento.Tipo,
                Asistio = vinculo.Asistio!.Value
            }));
        }

        private const string MensajeSlotOcupado =
            "Ya existe una sesion cargada para esa fecha, ese turno y ese numero de sesion.";

        private static string? Limpiar(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        private ActionResult? SoloStaff() =>
            Identidad.EsStaff(User) ? null : Forbid();

        private static EntrenamientoDto SoloElAtleta(EntrenamientoDto dto, int atletaId)
        {
            dto.Atletas = dto.Atletas.Where(a => a.AtletaId == atletaId).ToList();
            dto.CantidadAtletas = dto.Atletas.Count;
            dto.CantidadPresentes = dto.Atletas.Count(a => a.Asistio == true);
            dto.CantidadAusentes = dto.Atletas.Count(a => a.Asistio == false);
            dto.CantidadSinMarcar = dto.Atletas.Count(a => a.Asistio is null);
            dto.Equipos = dto.Equipos
                .Where(e => e.Miembros.Any(m => m.AtletaId == atletaId))
                .ToList();
            return dto;
        }
    }
}

using AccesoDatos.Repositorios;
using Controladores.Contratos;
using Entidades;
using Controladores.Seguridad;
using Entidades.DTOs;
using Entidades.Enums;
using Entidades.Mapeos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Controladores
{
    /// <summary>
    /// Alta, consulta y administracion de atletas.
    /// Accesible para cualquier usuario autenticado (entrenador o superadmin).
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AtletasController : ControllerBase, IAtletasController
    {
        private readonly IAtletaRepositorio _atletaRepositorio;

        public AtletasController(IAtletaRepositorio atletaRepositorio)
        {
            _atletaRepositorio = atletaRepositorio;
        }

        /// <summary>
        /// Lista atletas. Se puede buscar por nombre, apellido o DNI,
        /// e incluir los dados de baja con "incluirInactivos".
        /// Filtra por módulo (1 deportivo / 2 personalizados).
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AtletaDto>>> Listar(
            [FromQuery] string? busqueda,
            [FromQuery] bool incluirInactivos = false,
            [FromQuery] ModuloApp? modulo = null)
        {
            if (Identidad.EsAtleta(User))
            {
                var propio = Identidad.AtletaId(User);
                if (propio is null)
                {
                    return Ok(Array.Empty<AtletaDto>());
                }

                var propioAtleta = await _atletaRepositorio.ObtenerPorIdAsync(propio.Value);
                return Ok(propioAtleta is null ? Array.Empty<AtletaDto>() : new[] { propioAtleta.ToDto() });
            }

            var filtro = ResolverModuloConsulta(modulo);
            var atletas = await _atletaRepositorio.ObtenerTodosAsync(busqueda, incluirInactivos, filtro);
            return Ok(atletas.Select(a => a.ToDto()));
        }

        /// <summary>Devuelve un atleta por id.</summary>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<AtletaDto>> ObtenerPorId(int id)
        {
            if (Ajeno(id) is { } rechazo)
            {
                return rechazo;
            }

            var atleta = await _atletaRepositorio.ObtenerPorIdAsync(id);
            if (atleta is null)
            {
                return NotFound(new { mensaje = "Atleta no encontrado." });
            }

            return Ok(atleta.ToDto());
        }

        /// <summary>Busca un atleta por DNI.</summary>
        [HttpGet("dni/{dni}")]
        public async Task<ActionResult<AtletaDto>> ObtenerPorDni(
            string dni,
            [FromQuery] ModuloApp? modulo = null)
        {
            var filtro = ResolverModuloConsulta(modulo);
            var atleta = await _atletaRepositorio.ObtenerPorDniAsync(NormalizarDni(dni), filtro);
            if (atleta is null || Ajeno(atleta.Id) is not null)
            {
                return NotFound(new { mensaje = "Atleta no encontrado." });
            }

            return Ok(atleta.ToDto());
        }

        /// <summary>Da de alta un atleta.</summary>
        [HttpPost]
        public async Task<ActionResult<AtletaDto>> Crear([FromBody] CrearAtletaRequest request)
        {
            if (SoloStaff() is { } rechazo)
            {
                return rechazo;
            }

            var modulo = ResolverModuloAlta(request.Modulo);
            var dni = NormalizarDni(request.Dni);

            if (await _atletaRepositorio.ExisteDniAsync(dni, modulo))
            {
                return Conflict(new { mensaje = "Ya existe un atleta con ese DNI en este módulo." });
            }

            var atleta = new Atleta
            {
                Nombre = request.Nombre.Trim(),
                Apellido = request.Apellido.Trim(),
                FechaNacimiento = request.FechaNacimiento,
                Club = modulo == ModuloApp.EntrenamientosPersonalizados
                    ? null
                    : Limpiar(request.Club),
                Email = Limpiar(request.Email)?.ToLowerInvariant(),
                Dni = dni,
                Telefono = Limpiar(request.Telefono),
                Modulo = modulo,
                Activo = true,
                FechaAlta = ResolverFechaAlta(request.FechaAlta)
            };

            await _atletaRepositorio.CrearAsync(atleta);

            return CreatedAtAction(nameof(ObtenerPorId), new { id = atleta.Id }, atleta.ToDto());
        }

        /// <summary>Modifica los datos de un atleta.</summary>
        [HttpPut("{id:int}")]
        public async Task<ActionResult<AtletaDto>> Actualizar(int id, [FromBody] ActualizarAtletaRequest request)
        {
            if (SoloStaff() is { } rechazo)
            {
                return rechazo;
            }

            var atleta = await _atletaRepositorio.ObtenerPorIdAsync(id);
            if (atleta is null)
            {
                return NotFound(new { mensaje = "Atleta no encontrado." });
            }

            var dni = NormalizarDni(request.Dni);

            if (await _atletaRepositorio.ExisteDniAsync(dni, atleta.Modulo, excluirId: id))
            {
                return Conflict(new { mensaje = "Ya existe otro atleta con ese DNI en este módulo." });
            }

            atleta.Nombre = request.Nombre.Trim();
            atleta.Apellido = request.Apellido.Trim();
            atleta.FechaNacimiento = request.FechaNacimiento;
            atleta.Club = atleta.Modulo == ModuloApp.EntrenamientosPersonalizados
                ? null
                : Limpiar(request.Club);
            atleta.Email = Limpiar(request.Email)?.ToLowerInvariant();
            atleta.Dni = dni;
            atleta.Telefono = Limpiar(request.Telefono);
            if (request.FechaAlta is { } fechaAlta)
            {
                atleta.FechaAlta = ResolverFechaAlta(fechaAlta);
            }

            await _atletaRepositorio.ActualizarAsync(atleta);

            return Ok(atleta.ToDto());
        }

        /// <summary>
        /// Da de baja un atleta (baja logica). El registro se conserva
        /// para no perder su historial de entrenamientos.
        /// </summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DarDeBaja(int id)
        {
            if (SoloStaff() is { } rechazo)
            {
                return rechazo;
            }

            var atleta = await _atletaRepositorio.ObtenerPorIdAsync(id);
            if (atleta is null)
            {
                return NotFound(new { mensaje = "Atleta no encontrado." });
            }

            atleta.Activo = false;
            await _atletaRepositorio.ActualizarAsync(atleta);

            return NoContent();
        }

        /// <summary>Reactiva un atleta dado de baja.</summary>
        [HttpPatch("{id:int}/estado")]
        public async Task<ActionResult<AtletaDto>> CambiarEstado(int id, [FromBody] ActualizarEstadoAtletaRequest request)
        {
            if (SoloStaff() is { } rechazo)
            {
                return rechazo;
            }

            var atleta = await _atletaRepositorio.ObtenerPorIdAsync(id);
            if (atleta is null)
            {
                return NotFound(new { mensaje = "Atleta no encontrado." });
            }

            atleta.Activo = request.Activo;
            await _atletaRepositorio.ActualizarAsync(atleta);

            return Ok(atleta.ToDto());
        }

        /// <summary>Guarda el cuestionario de ingreso (puede quedar incompleto).</summary>
        [HttpPut("{id:int}/cuestionario")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<AtletaDto>> GuardarCuestionario(
            int id, [FromBody] GuardarCuestionarioRequest request)
        {
            var atleta = await _atletaRepositorio.ObtenerPorIdAsync(id);
            if (atleta is null)
            {
                return NotFound(new { mensaje = "Alumno no encontrado." });
            }

            if (atleta.Modulo != ModuloApp.EntrenamientosPersonalizados)
            {
                return BadRequest(new { mensaje = "El cuestionario solo aplica a alumnos del módulo personalizado." });
            }

            var json = string.IsNullOrWhiteSpace(request.CuestionarioJson)
                ? "{}"
                : request.CuestionarioJson.Trim();
            if (json.Length > 50_000)
            {
                return BadRequest(new { mensaje = "El cuestionario es demasiado grande." });
            }

            atleta.CuestionarioJson = json;
            atleta.CuestionarioCompleto = request.Completo;
            await _atletaRepositorio.ActualizarAsync(atleta);

            return Ok(atleta.ToDto());
        }

        /// <summary>Guarda los colores de identificacion de varios atletas.</summary>
        [HttpPut("colores")]
        [Authorize(Roles = Identidad.RolesStaff)]
        public async Task<ActionResult<IEnumerable<AtletaDto>>> GuardarColores(
            [FromBody] GuardarColoresAtletasRequest request)
        {
            var ids = request.Colores.Select(c => c.AtletaId).Distinct().ToList();
            var atletas = await _atletaRepositorio.ObtenerPorIdsAsync(ids);

            if (atletas.Count != ids.Count)
            {
                return BadRequest(new { mensaje = "Alguno de los atletas indicados no existe." });
            }

            var porId = atletas.ToDictionary(a => a.Id);
            foreach (var item in request.Colores)
            {
                porId[item.AtletaId].Color = GuardarColoresAtletasRequest.Normalizar(item.Color);
            }

            await _atletaRepositorio.GuardarCambiosAsync();

            return Ok(atletas
                .OrderBy(a => a.Apellido)
                .ThenBy(a => a.Nombre)
                .Select(a => a.ToDto()));
        }

        /// <summary>Quita puntos y espacios del DNI para guardarlo siempre igual.</summary>
        private static string NormalizarDni(string dni) =>
            new(dni.Where(c => char.IsDigit(c)).ToArray());

        private static string? Limpiar(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        private static DateTime ResolverFechaAlta(DateOnly? fecha) =>
            fecha is { } f
                ? DateTime.SpecifyKind(f.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc)
                : DateTime.UtcNow;

        private ActionResult? SoloStaff() =>
            Identidad.EsStaff(User) ? null : Forbid();

        /// <summary>
        /// SuperAdmin filtra por el módulo pedido (o deportivo si no manda nada).
        /// El resto queda fijo al módulo de su cuenta.
        /// </summary>
        private ModuloApp ResolverModuloConsulta(ModuloApp? pedido)
        {
            if (!Identidad.EsSuperAdmin(User))
            {
                return Identidad.Modulo(User) ?? ModuloApp.EntrenamientoDeportivo;
            }

            return pedido is { } m && Enum.IsDefined(typeof(ModuloApp), m)
                ? m
                : ModuloApp.EntrenamientoDeportivo;
        }

        private ModuloApp ResolverModuloAlta(ModuloApp pedido)
        {
            if (!Identidad.EsSuperAdmin(User))
            {
                return Identidad.Modulo(User) ?? ModuloApp.EntrenamientoDeportivo;
            }

            return Enum.IsDefined(typeof(ModuloApp), pedido)
                ? pedido
                : ModuloApp.EntrenamientoDeportivo;
        }

        /// <summary>El atleta solo puede ver su propia ficha.</summary>
        private ActionResult? Ajeno(int atletaId)
        {
            if (!Identidad.EsAtleta(User))
            {
                return null;
            }

            return Identidad.AtletaId(User) == atletaId
                ? null
                : NotFound(new { mensaje = "Atleta no encontrado." });
        }
    }
}

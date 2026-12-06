using Entidades.DTOs;
using Entidades.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Controladores.Contratos
{
    /// <summary>
    /// Contrato del controlador de atletas.
    /// </summary>
    public interface IAtletasController
    {
        Task<ActionResult<IEnumerable<AtletaDto>>> Listar(
            string? busqueda,
            bool incluirInactivos,
            ModuloApp? modulo);

        Task<ActionResult<AtletaDto>> ObtenerPorId(int id);

        Task<ActionResult<AtletaDto>> ObtenerPorDni(string dni, ModuloApp? modulo);

        Task<ActionResult<AtletaDto>> Crear(CrearAtletaRequest request);

        Task<ActionResult<AtletaDto>> Actualizar(int id, ActualizarAtletaRequest request);

        Task<IActionResult> DarDeBaja(int id);

        Task<ActionResult<AtletaDto>> CambiarEstado(int id, ActualizarEstadoAtletaRequest request);

        Task<ActionResult<AtletaDto>> GuardarCuestionario(int id, GuardarCuestionarioRequest request);

        Task<ActionResult<IEnumerable<AtletaDto>>> GuardarColores(GuardarColoresAtletasRequest request);
    }
}

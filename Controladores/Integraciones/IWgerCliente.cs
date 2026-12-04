using Entidades.DTOs;

namespace Controladores.Integraciones
{
    public interface IWgerCliente
    {
        Task<IReadOnlyList<GrupoMuscularDto>> ListarGruposAsync(
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<EjercicioCatalogoDto>> BuscarAsync(
            string? q,
            int? categoriaId = null,
            CancellationToken cancellationToken = default);
    }
}

using Entidades.DTOs;

namespace Controladores.Integraciones
{
    public interface IWgerCliente
    {
        Task<IReadOnlyList<EjercicioCatalogoDto>> BuscarAsync(
            string? q,
            CancellationToken cancellationToken = default);
    }
}

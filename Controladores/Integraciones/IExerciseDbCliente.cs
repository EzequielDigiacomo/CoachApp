using Entidades.DTOs;

namespace Controladores.Integraciones
{
    /// <summary>Catálogo ExerciseDB V1 free (GIF 180p, sin API key).</summary>
    public interface IExerciseDbCliente
    {
        Task<IReadOnlyList<GrupoMuscularDto>> ListarGruposAsync(
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<EjercicioCatalogoDto>> BuscarAsync(
            string? q,
            string? bodyPart = null,
            CancellationToken cancellationToken = default);
    }
}

using Entidades.DTOs;

namespace Controladores.Integraciones
{
    /// <summary>Catálogo ExerciseDB V2 (AscendAPI / RapidAPI) con video MP4.</summary>
    public interface IExerciseDbCliente
    {
        bool EstaConfigurado { get; }

        Task<IReadOnlyList<GrupoMuscularDto>> ListarGruposAsync(
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<EjercicioCatalogoDto>> BuscarAsync(
            string? q,
            string? bodyPart = null,
            CancellationToken cancellationToken = default);
    }
}

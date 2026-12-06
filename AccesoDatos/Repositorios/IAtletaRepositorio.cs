using Entidades;
using Entidades.Enums;

namespace AccesoDatos.Repositorios
{
    public interface IAtletaRepositorio
    {
        /// <summary>
        /// Lista atletas, opcionalmente filtrando por nombre, apellido o DNI.
        /// Por defecto excluye los dados de baja.
        /// </summary>
        Task<List<Atleta>> ObtenerTodosAsync(
            string? busqueda,
            bool incluirInactivos,
            ModuloApp? modulo = null);

        Task<Atleta?> ObtenerPorIdAsync(int id);

        Task<Atleta?> ObtenerPorDniAsync(string dni, ModuloApp? modulo = null);

        Task<bool> ExisteDniAsync(string dni, ModuloApp modulo, int? excluirId = null);

        Task<Atleta> CrearAsync(Atleta atleta);

        Task ActualizarAsync(Atleta atleta);

        /// <summary>Trae varios atletas por id, para actualizar colores en lote.</summary>
        Task<List<Atleta>> ObtenerPorIdsAsync(IEnumerable<int> ids);

        /// <summary>Persiste cambios ya aplicados a las entidades rastreadas.</summary>
        Task GuardarCambiosAsync();
    }
}

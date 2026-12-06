using Entidades;
using Entidades.Enums;
using Microsoft.EntityFrameworkCore;

namespace AccesoDatos.Repositorios
{
    public class AtletaRepositorio : IAtletaRepositorio
    {
        private readonly CoachDbContext _context;

        public AtletaRepositorio(CoachDbContext context)
        {
            _context = context;
        }

        public async Task<List<Atleta>> ObtenerTodosAsync(
            string? busqueda,
            bool incluirInactivos,
            ModuloApp? modulo = null)
        {
            var query = _context.Atletas.AsNoTracking();

            if (modulo is { } m)
            {
                query = query.Where(a => a.Modulo == m);
            }

            if (!incluirInactivos)
            {
                query = query.Where(a => a.Activo);
            }

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                var texto = busqueda.Trim();

                query = query.Where(a =>
                    EF.Functions.ILike(a.Nombre, $"%{texto}%") ||
                    EF.Functions.ILike(a.Apellido, $"%{texto}%") ||
                    a.Dni.Contains(texto));
            }

            return await query
                .OrderBy(a => a.Apellido)
                .ThenBy(a => a.Nombre)
                .Take(Entidades.Util.Paginacion.TamanoMaximo)
                .ToListAsync();
        }

        public Task<Atleta?> ObtenerPorIdAsync(int id) =>
            _context.Atletas.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);

        public Task<Atleta?> ObtenerPorDniAsync(string dni, ModuloApp? modulo = null)
        {
            var query = _context.Atletas.AsNoTracking().Where(a => a.Dni == dni);
            if (modulo is { } m)
            {
                query = query.Where(a => a.Modulo == m);
            }

            return query.FirstOrDefaultAsync();
        }

        public Task<bool> ExisteDniAsync(string dni, ModuloApp modulo, int? excluirId = null) =>
            _context.Atletas.AnyAsync(a =>
                a.Dni == dni &&
                a.Modulo == modulo &&
                (excluirId == null || a.Id != excluirId));

        public async Task<Atleta> CrearAsync(Atleta atleta)
        {
            _context.Atletas.Add(atleta);
            await _context.SaveChangesAsync();
            return atleta;
        }

        public async Task ActualizarAsync(Atleta atleta)
        {
            _context.Atletas.Update(atleta);
            await _context.SaveChangesAsync();
        }

        public Task<List<Atleta>> ObtenerPorIdsAsync(IEnumerable<int> ids)
        {
            var lista = ids.Distinct().ToList();
            return _context.Atletas
                .AsNoTracking()
                .Where(a => lista.Contains(a.Id))
                .ToListAsync();
        }

        public Task GuardarCambiosAsync() => _context.SaveChangesAsync();
    }
}

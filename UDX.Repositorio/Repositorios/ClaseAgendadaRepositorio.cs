using Microsoft.EntityFrameworkCore;
using UDX.BD.Datos;
using UDX.BD.Datos.Entity;

namespace UDX.Repositorio.Repositorios
{
    public class ClaseAgendadaRepositorio : Repositorio<ClaseAgendada>, IClaseAgendadaRepositorio
    {
        public ClaseAgendadaRepositorio(AppDbContext context) : base(context)
        {
        }

        public async Task<PerfilDocente?> ObtenerPerfilDocentePorIdAsync(int docenteId)
        {
            return await _context.PerfilesDocentes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == docenteId);
        }

        public async Task<PerfilPadre?> ObtenerPerfilPadrePorIdAsync(int padreId)
        {
            return await _context.PerfilesPadres
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == padreId);
        }

        public async Task<List<ClaseAgendada>> ObtenerPorDocenteAsync(int docenteId, ClaseAgendada.Stat? status = null)
        {
            var query = QueryConDetalles()
                .AsNoTracking()
                .Where(c => c.TeacherId == docenteId);

            if (status.HasValue)
            {
                query = query.Where(c => c.Status == status.Value);
            }

            return await query
                .OrderBy(c => c.ScheduledAt)
                .ToListAsync();
        }

        public async Task<List<ClaseAgendada>> ObtenerPorPadreAsync(int padreId, ClaseAgendada.Stat? status = null)
        {
            var query = QueryConDetalles()
                .AsNoTracking()
                .Where(c => c.ParentId == padreId);

            if (status.HasValue)
            {
                query = query.Where(c => c.Status == status.Value);
            }

            return await query
                .OrderBy(c => c.ScheduledAt)
                .ToListAsync();
        }

        public async Task<ClaseAgendada?> ObtenerConDetallePorIdAsync(int id)
        {
            return await QueryConDetalles()
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<ResultadoEliminarClase> EliminarClaseAsync(int id)
        {
            var clase = await _context.ClasesAgendadas
                .FirstOrDefaultAsync(c => c.Id == id);

            if (clase == null)
            {
                return ResultadoEliminarClase.NoEncontrada;
            }

            // Los pagos son historial contable: si existen, la clase no se borra.
            var tienePagos = await _context.PagosDocentes
                .AnyAsync(p => p.ClaseAgendadaId == id);

            if (tienePagos)
            {
                return ResultadoEliminarClase.TienePagos;
            }

            _context.ClasesAgendadas.Remove(clase);
            await _context.SaveChangesAsync();

            return ResultadoEliminarClase.Eliminada;
        }

        private IQueryable<ClaseAgendada> QueryConDetalles()
        {
            return _context.ClasesAgendadas
                .Include(c => c.Parent).ThenInclude(p => p.User)
                .Include(c => c.Parent).ThenInclude(p => p.Hijo)
                .Include(c => c.Hijo)
                .Include(c => c.Teacher).ThenInclude(t => t.User)
                .Include(c => c.Subject)
                .Include(c => c.Academy);
        }
    }
}

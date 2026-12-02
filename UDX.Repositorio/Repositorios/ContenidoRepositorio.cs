using Microsoft.EntityFrameworkCore;
using UDX.BD.Datos;
using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public class ContenidoRepositorio : Repositorio<Contenido>, IContenidoRepositorio
    {
        public ContenidoRepositorio(AppDbContext context) : base(context)
        {
        }

        public async Task<PerfilDocente?> ObtenerPerfilDocentePorUserIdAsync(int userId)
        {
            return await _context.PerfilesDocentes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<bool> EsDocenteDeLaMateriaAsync(int perfilDocenteId, int materiaId)
        {
            return await _context.DocentesMaterias
                .AnyAsync(dm =>
                    dm.TeacherId == perfilDocenteId &&
                    dm.MateriaId == materiaId);
        }

        public async Task<bool> EsMiembroActivoDeAcademiaAsync(int perfilDocenteId, int academyId)
        {
            return await _context.DocentesAcademias
                .AnyAsync(da =>
                    da.TeacherId == perfilDocenteId &&
                    da.AcademyId == academyId &&
                    da.IsActive);
        }

        public async Task<Hijo?> ObtenerHijoPorIdAsync(int hijoId)
        {
            return await _context.Hijos
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == hijoId);
        }

        public async Task<bool> EstaAlumnoInscriptoAsync(int perfilDocenteId, int academyId, int hijoParentId)
        {
            return await _context.SolicitudesClases
                .AnyAsync(s =>
                    s.Status == SolicitudClase.Stat.ACCEPTED &&
                    s.DocenteId == perfilDocenteId &&
                    s.AcademyId == academyId &&
                    s.Parent.UserId == hijoParentId);
        }

        public async Task<List<ContenidoResponseDTO>> ListarAccesiblesAsync(int userId, string? rol, int? materiaId, int? hijoId, int? academyId)
        {
            var query = FiltrarAccesibles(_context.Contenidos.AsNoTracking(), userId, rol);

            if (materiaId.HasValue)
            {
                query = query.Where(c => c.MateriaId == materiaId.Value);
            }

            if (hijoId.HasValue)
            {
                query = query.Where(c => c.HijoId == hijoId.Value);
            }

            if (academyId.HasValue)
            {
                query = query.Where(c => c.AcademyId == academyId.Value);
            }

            return await query
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new ContenidoResponseDTO
                {
                    Id = c.Id,
                    Title = c.Title,
                    CreatedAt = c.CreatedAt,
                    MateriaId = c.MateriaId,
                    MateriaName = c.Materia.Name,
                    HijoId = c.HijoId,
                    HijoName = c.Hijo.Name,
                    AcademyId = c.AcademyId,
                    AcademyName = c.Academy != null ? c.Academy.Name : null,
                    TeacherName = c.Teacher.Name,
                    DownloadUrl = "/api/Contenido/" + c.Id + "/archivo"
                })
                .ToListAsync();
        }

        public async Task<Contenido?> ObtenerConDetallePorIdAsync(int id)
        {
            return await _context.Contenidos
                .AsNoTracking()
                .Include(c => c.Materia)
                .Include(c => c.Hijo)
                .Include(c => c.Academy)
                .Include(c => c.Teacher)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<bool> PuedeAccederAsync(int contenidoId, int userId, string? rol)
        {
            return await FiltrarAccesibles(_context.Contenidos, userId, rol)
                .AnyAsync(c => c.Id == contenidoId);
        }

        private IQueryable<Contenido> FiltrarAccesibles(IQueryable<Contenido> query, int userId, string? rol)
        {
            if (rol == "ADMIN")
            {
                return query;
            }

            return query.Where(c =>
                c.TeacherId == userId ||
                (c.Academy != null && c.Academy.ResponsableId == userId) ||
                (c.ParentId == userId &&
                 c.AcademyId != null &&
                 _context.SolicitudesClases.Any(s =>
                     s.Status == SolicitudClase.Stat.ACCEPTED &&
                     s.AcademyId == c.AcademyId &&
                     s.Parent.UserId == userId &&
                     s.Docente.UserId == c.TeacherId)));
        }
    }
}

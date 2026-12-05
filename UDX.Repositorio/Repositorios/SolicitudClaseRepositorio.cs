using Microsoft.EntityFrameworkCore;
using UDX.BD.Datos;
using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public class SolicitudClaseRepositorio : Repositorio<SolicitudClase>, ISolicitudClaseRepositorio
    {
        public SolicitudClaseRepositorio(AppDbContext context) : base(context)
        {
        }

        public async Task<PerfilPadre?> ObtenerPerfilPadrePorIdAsync(int parentId)
        {
            return await _context.PerfilesPadres
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == parentId);
        }

        public async Task<PerfilPadre?> ObtenerPerfilPadrePorUserIdAsync(int userId)
        {
            return await _context.PerfilesPadres
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<PerfilDocente?> ObtenerPerfilDocentePorIdAsync(int docenteId)
        {
            return await _context.PerfilesDocentes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == docenteId);
        }

        public async Task<Hijo?> ObtenerHijoDelPadreAsync(int hijoId, int parentUserId)
        {
            return await _context.Hijos
                .AsNoTracking()
                .FirstOrDefaultAsync(h =>
                    h.Id == hijoId &&
                    h.ParentId == parentUserId);
        }

        public async Task<bool> TieneAcademiaActivaAsync(int docenteId)
        {
            return await _context.DocentesAcademias
                .AnyAsync(da =>
                    da.TeacherId == docenteId &&
                    da.IsActive &&
                    da.Academy != null &&
                    da.Academy.IsActive);
        }

        public async Task<bool> ExisteMateriaAsync(int materiaId)
        {
            return await _context.Materias
                .AnyAsync(m => m.Id == materiaId);
        }

        public async Task<DocenteMateria?> ObtenerOfertaMateriaAsync(int docenteId, int materiaId, string level)
        {
            return await _context.DocentesMaterias
                .AsNoTracking()
                .FirstOrDefaultAsync(dm =>
                    dm.TeacherId == docenteId &&
                    dm.MateriaId == materiaId &&
                    dm.Level == level);
        }

        public async Task<Academia?> ObtenerAcademiaActivaPorIdAsync(int academyId)
        {
            return await _context.Academias
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == academyId && a.IsActive);
        }

        public async Task<bool> PerteneceAAcademiaActivaAsync(int docenteId, int academyId)
        {
            return await _context.DocentesAcademias
                .AnyAsync(da =>
                    da.TeacherId == docenteId &&
                    da.AcademyId == academyId &&
                    da.IsActive);
        }

        public async Task<List<SolicitudClaseDTO>> ListarPorDocenteAsync(int docenteId, SolicitudClase.Stat? status = null)
        {
            var query = _context.SolicitudesClases
                .AsNoTracking()
                .Where(s => s.DocenteId == docenteId);

            if (status.HasValue)
            {
                query = query.Where(s => s.Status == status.Value);
            }

            return await query
                .OrderByDescending(s => s.RequestedAt)
                .Select(s => new SolicitudClaseDTO
                {
                    Id = s.Id,
                    Status = s.Status.ToString(),
                    RequestedAt = s.RequestedAt,
                    Schedule = s.Schedule,
                    Duration = s.Duration,
                    Notes = s.Notes,
                    Message = s.Message,
                    Modalidad = s.Modalidad.ToString(),
                    ParentId = s.ParentId,
                    ParentName = s.Parent.User.Name,
                    HijoId = s.HijoId,
                    HijoName = s.Hijo != null ? s.Hijo.Name : "",
                    DocenteId = s.DocenteId,
                    DocenteName = s.Docente.User.Name,
                    AcademyId = s.AcademyId,
                    AcademyName = s.Academy != null ? s.Academy.Name : "",
                    MateriaId = s.MateriaId,
                    MateriaName = s.Materia.Name,
                    Level = s.Level
                })
                .ToListAsync();
        }

        public async Task<List<SolicitudClaseDTO>> ListarPorPadreAsync(int parentId)
        {
            var solicitudes = await _context.SolicitudesClases
                .AsNoTracking()
                .Include(s => s.Parent).ThenInclude(p => p.User)
                .Include(s => s.Hijo)
                .Include(s => s.Docente).ThenInclude(d => d.User)
                .Include(s => s.Academy)
                .Include(s => s.Materia)
                .Where(s => s.ParentId == parentId)
                .OrderByDescending(s => s.RequestedAt)
                .ToListAsync();

            return solicitudes.Select(MapearDTO).ToList();
        }

        public async Task<SolicitudClase?> ObtenerConDetallePorIdAsync(int id)
        {
            return await _context.SolicitudesClases
                .AsNoTracking()
                .Include(s => s.Parent).ThenInclude(p => p.User)
                .Include(s => s.Hijo)
                .Include(s => s.Docente).ThenInclude(d => d.User)
                .Include(s => s.Academy)
                .Include(s => s.Materia)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<SolicitudClaseDTO?> ObtenerDTOPorIdAsync(int id)
        {
            var solicitud = await ObtenerConDetallePorIdAsync(id);
            return solicitud == null ? null : MapearDTO(solicitud);
        }

        public async Task AceptarSolicitudAsync(int solicitudId, int academiaId, ClaseAgendada clase)
        {
            var solicitud = await _context.SolicitudesClases
                .FirstOrDefaultAsync(s => s.Id == solicitudId);

            if (solicitud == null)
            {
                return;
            }

            solicitud.AcademyId = academiaId;
            solicitud.Status = SolicitudClase.Stat.ACCEPTED;
            _context.ClasesAgendadas.Add(clase);

            await _context.SaveChangesAsync();
        }

        public async Task RechazarSolicitudAsync(int solicitudId)
        {
            var solicitud = await _context.SolicitudesClases
                .FirstOrDefaultAsync(s => s.Id == solicitudId);

            if (solicitud == null)
            {
                return;
            }

            solicitud.AcademyId = null;
            solicitud.Status = SolicitudClase.Stat.DECLINED;

            await _context.SaveChangesAsync();
        }

        public async Task<ResultadoEliminarSolicitud> EliminarSolicitudAsync(int solicitudId)
        {
            var solicitud = await _context.SolicitudesClases
                .FirstOrDefaultAsync(s => s.Id == solicitudId);

            if (solicitud == null)
            {
                return ResultadoEliminarSolicitud.NoEncontrada;
            }

            // Una solicitud aceptada genera una clase agendada. La clase se elimina
            // junto con la solicitud para no dejar una clase "huérfana" que apunte a
            // una solicitud inexistente. Si la clase ya tiene pagos asociados, no se
            // puede borrar sin afectar el historial contable.
            var clases = await _context.ClasesAgendadas
                .Where(c => c.RequestId == solicitudId)
                .ToListAsync();

            if (clases.Count > 0)
            {
                var claseIds = clases.Select(c => c.Id).ToList();

                var tienePagos = await _context.PagosDocentes
                    .AnyAsync(p => claseIds.Contains(p.ClaseAgendadaId));

                if (tienePagos)
                {
                    return ResultadoEliminarSolicitud.TienePagos;
                }

                _context.ClasesAgendadas.RemoveRange(clases);
            }

            _context.SolicitudesClases.Remove(solicitud);
            await _context.SaveChangesAsync();

            return ResultadoEliminarSolicitud.Eliminada;
        }

        private static SolicitudClaseDTO MapearDTO(SolicitudClase s) => new()
        {
            Id = s.Id,
            Status = s.Status.ToString(),
            RequestedAt = s.RequestedAt,
            Schedule = s.Schedule,
            Duration = s.Duration,
            Notes = s.Notes,
            Message = s.Message,
            Modalidad = s.Modalidad.ToString(),
            ParentId = s.ParentId,
            ParentName = s.Parent?.User?.Name ?? "",
            HijoId = s.HijoId,
            HijoName = s.Hijo?.Name ?? "",
            DocenteId = s.DocenteId,
            DocenteName = s.Docente?.User?.Name ?? "",
            AcademyId = s.AcademyId,
            AcademyName = s.Academy?.Name ?? "",
            MateriaId = s.MateriaId,
            MateriaName = s.Materia?.Name ?? "",
            Level = s.Level
        };
    }
}

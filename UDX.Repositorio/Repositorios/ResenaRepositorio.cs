using Microsoft.EntityFrameworkCore;
using UDX.BD.Datos;
using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public class ResenaRepositorio : Repositorio<Resena>, IResenaRepositorio
    {
        public ResenaRepositorio(AppDbContext context) : base(context)
        {
        }

        public async Task<PerfilDocente?> BuscarPerfilDocenteAsync(int teacherId)
        {
            var perfil = await _context.PerfilesDocentes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == teacherId);

            perfil ??= await _context.PerfilesDocentes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == teacherId);

            return perfil;
        }

        public async Task<PerfilPadre?> BuscarPerfilPadrePorUserIdAsync(int userId)
        {
            return await _context.PerfilesPadres
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<List<ResenaDetalleDTO>> ObtenerResenasDocenteAsync(int perfilDocenteId)
        {
            return await _context.Resenas
                .AsNoTracking()
                .Where(r => r.TeacherId == perfilDocenteId)
                .Include(r => r.Author)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ResenaDetalleDTO
                {
                    Id = r.Id,
                    TeacherId = r.TeacherId,
                    AutorNombre = r.Author != null && !string.IsNullOrWhiteSpace(r.Author.Name)
                        ? r.Author.Name
                        : "Familia UdX",
                    Calificacion = r.Rating,
                    Comentario = r.Comment,
                    Fecha = r.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<bool> YaOpinoAsync(int perfilDocenteId, int authorUserId)
        {
            return await _context.Resenas
                .AnyAsync(r => r.TeacherId == perfilDocenteId && r.authorResena == authorUserId);
        }

        public async Task<bool> TieneClaseOSolicitudAceptadaAsync(int perfilPadreId, int perfilDocenteId, int docenteUserId)
        {
            var tieneClaseAgendada = await _context.ClasesAgendadas
                .AnyAsync(c => c.ParentId == perfilPadreId &&
                              (c.TeacherId == perfilDocenteId || c.TeacherId == docenteUserId));

            if (tieneClaseAgendada)
            {
                return true;
            }

            return await _context.SolicitudesClases
                .AnyAsync(s => s.ParentId == perfilPadreId &&
                              (s.DocenteId == perfilDocenteId || s.DocenteId == docenteUserId) &&
                               s.Status == SolicitudClase.Stat.ACCEPTED);
        }

        public async Task<(int Id, float NuevoPromedio, int CantidadResenas)> CrearYRecalcularRatingAsync(Resena entidad)
        {
            await using var transaction = _context.Database.IsRelational()
                ? await _context.Database.BeginTransactionAsync()
                : null;

            _context.Resenas.Add(entidad);
            await _context.SaveChangesAsync();

            var todasResenas = await _context.Resenas
                .AsNoTracking()
                .Where(r => r.TeacherId == entidad.TeacherId)
                .ToListAsync();

            int cantidad = todasResenas.Count;
            float nuevoPromedio = cantidad > 0
                ? (float)Math.Round(todasResenas.Average(r => r.Rating), 1)
                : 0f;

            var perfilDocente = await _context.PerfilesDocentes
                .FirstOrDefaultAsync(p => p.Id == entidad.TeacherId);

            if (perfilDocente != null)
            {
                perfilDocente.RatingAvg = nuevoPromedio;
                perfilDocente.RatinCount = cantidad;
                await _context.SaveChangesAsync();
            }

            if (transaction != null)
            {
                await transaction.CommitAsync();
            }

            return (entidad.Id, nuevoPromedio, cantidad);
        }
    }
}

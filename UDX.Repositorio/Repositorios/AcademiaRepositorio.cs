using Microsoft.EntityFrameworkCore;
using UDX.BD.Datos;
using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public class AcademiaRepositorio : Repositorio<Academia>, IAcademiaRepositorio
    {
        public AcademiaRepositorio(AppDbContext context) : base(context)
        {
        }

        public async Task<PerfilDocente?> ObtenerPerfilDocentePorUserIdAsync(int userId)
        {
            return await _context.PerfilesDocentes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<bool> TieneAcademiaOficialAsync(int responsableId)
        {
            return await _context.Academias
                .AnyAsync(a => a.ResponsableId == responsableId && !a.IsPersonal);
        }

        public async Task<Academia> CrearConMembresiaAsync(Academia academia, int perfilDocenteId)
        {
            _context.Academias.Add(academia);
            await _context.SaveChangesAsync();

            var membresia = new DocenteAcademia
            {
                TeacherId = perfilDocenteId,
                AcademyId = academia.Id,
                JoinedAt = DateTime.UtcNow,
                IsActive = true
            };

            _context.DocentesAcademias.Add(membresia);
            await _context.SaveChangesAsync();

            return academia;
        }

        public async Task<List<AcademiaDTO>> ListarPublicasActivasAsync()
        {
            return await _context.Academias
                .AsNoTracking()
                .Where(a => !a.IsPersonal && a.IsActive)
                .OrderBy(a => a.Name)
                .Select(a => new AcademiaDTO
                {
                    Id = a.Id,
                    Name = a.Name,
                    Description = a.Description,
                    Code = a.Code,
                    CreatedAt = a.CreatedAt,
                    Location = a.Location,
                    Phone = a.Phone,
                    Email = a.Email,
                    Foto = a.Foto,
                    ResponsableId = a.ResponsableId,
                    IsActive = a.IsActive,
                    PricePerHour = a.PricePerHour,
                    PricePerCourse = a.PricePerCourse
                })
                .ToListAsync();
        }

        public async Task<Academia?> ObtenerMiAcademiaAsync(int responsableId)
        {
            return await _context.Academias
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.ResponsableId == responsableId && !a.IsPersonal);
        }

        public async Task<AcademiaDTO?> ObtenerPublicaPorNombreAsync(string nombre)
        {
            return await _context.Academias
                .AsNoTracking()
                .Where(a => a.Name.ToLower() == nombre.ToLower() && !a.IsPersonal && a.IsActive)
                .Select(a => new AcademiaDTO
                {
                    Id = a.Id,
                    Name = a.Name,
                    Description = a.Description,
                    Code = a.Code,
                    CreatedAt = a.CreatedAt,
                    Location = a.Location,
                    Phone = a.Phone,
                    Email = a.Email,
                    Foto = a.Foto,
                    ResponsableId = a.ResponsableId,
                    IsActive = a.IsActive,
                    PricePerHour = a.PricePerHour,
                    PricePerCourse = a.PricePerCourse
                })
                .FirstOrDefaultAsync();
        }

        public async Task<AcademiaDTO?> ObtenerPublicaPorCodigoAsync(string codigo)
        {
            return await _context.Academias
                .AsNoTracking()
                .Where(a => a.Code.ToUpper() == codigo.ToUpper() && !a.IsPersonal && a.IsActive)
                .Select(a => new AcademiaDTO
                {
                    Id = a.Id,
                    Name = a.Name,
                    Description = a.Description,
                    Code = a.Code,
                    CreatedAt = a.CreatedAt,
                    Location = a.Location,
                    Phone = a.Phone,
                    Email = a.Email,
                    Foto = a.Foto,
                    ResponsableId = a.ResponsableId,
                    IsActive = a.IsActive,
                    PricePerHour = a.PricePerHour,
                    PricePerCourse = a.PricePerCourse
                })
                .FirstOrDefaultAsync();
        }

        public async Task<List<DocenteAcademiaDTO>> ObtenerDocentesPorAcademiaAsync(int academiaId)
        {
            var membresias = await _context.DocentesAcademias
                .AsNoTracking()
                .Where(da => da.AcademyId == academiaId && da.IsActive)
                .Include(da => da.Teacher)
                    .ThenInclude(p => p.User)
                .Include(da => da.Teacher)
                    .ThenInclude(p => p.DocentesMaterias)
                        .ThenInclude(dm => dm.Materia)
                .ToListAsync();

            return membresias
                .OrderBy(da => da.Teacher.User?.Name ?? string.Empty)
                .Select(da => new DocenteAcademiaDTO
                {
                    Id = da.Teacher.Id,
                    Nombre = da.Teacher.User?.Name ?? "Docente",
                    Foto = da.Teacher.ProfileImage,
                    Location = da.Teacher.Location,
                    Credenciales = da.Teacher.Credentials,
                    Calificacion = da.Teacher.RatingAvg,
                    CantidadResenas = da.Teacher.RatinCount,
                    Verificado = da.Teacher.Verified,
                    Disponibilidad = da.Teacher.Availability,
                    Materias = da.Teacher.DocentesMaterias?
                        .Where(dm => dm.Materia != null)
                        .Select(dm => dm.Materia.Name)
                        .ToList() ?? new List<string>()
                })
                .ToList();
        }

        public async Task<Academia?> ObtenerNoPersonalPorIdAsync(int id)
        {
            return await _context.Academias
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id && !a.IsPersonal);
        }

        public async Task<Usuario?> ObtenerUsuarioPorIdAsync(int userId)
        {
            return await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);
        }

        public async Task<bool> TieneClasesAgendadasAsync(int academiaId)
        {
            return await _context.ClasesAgendadas
                .AnyAsync(c => c.AcademyId == academiaId);
        }

        public async Task<bool> EliminarAcademiaAsync(int id)
        {
            await using var transaction = _context.Database.IsRelational()
                ? await _context.Database.BeginTransactionAsync()
                : null;

            try
            {
                var academia = await _context.Academias
                    .FirstOrDefaultAsync(a => a.Id == id);

                if (academia == null)
                {
                    return false;
                }

                if (await _context.ClasesAgendadas.AnyAsync(c => c.AcademyId == id))
                {
                    return false;
                }

                var membresias = await _context.DocentesAcademias
                    .Where(da => da.AcademyId == id)
                    .ToListAsync();
                if (membresias.Count > 0)
                {
                    _context.DocentesAcademias.RemoveRange(membresias);
                }

                var solicitudes = await _context.SolicitudesClases
                    .Where(s => s.AcademyId == id)
                    .ToListAsync();
                foreach (var solicitud in solicitudes)
                {
                    solicitud.AcademyId = null;
                }

                var contenidos = await _context.Contenidos
                    .Where(c => c.AcademyId == id)
                    .ToListAsync();
                foreach (var contenido in contenidos)
                {
                    contenido.AcademyId = null;
                }

                _context.Academias.Remove(academia);
                await _context.SaveChangesAsync();

                if (transaction != null)
                {
                    await transaction.CommitAsync();
                }

                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                if (transaction != null)
                {
                    await transaction.RollbackAsync();
                }

                // Si la academia ya no existe, la eliminación es idempotente.
                var existe = await _context.Academias.AnyAsync(a => a.Id == id);
                return !existe;
            }
            catch
            {
                if (transaction != null)
                {
                    await transaction.RollbackAsync();
                }
                throw;
            }
        }
    }
}

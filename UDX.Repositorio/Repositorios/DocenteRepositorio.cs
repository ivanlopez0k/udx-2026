using Microsoft.EntityFrameworkCore;
using UDX.BD.Datos;
using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public class DocenteRepositorio : Repositorio<PerfilDocente>, IDocenteRepositorio
    {
        public DocenteRepositorio(AppDbContext context) : base(context)
        {
        }

        public async Task<BusquedaDocenteResponseDTO> BuscarAsync(
            string? materia,
            string? ubicacion,
            decimal? minPrecio,
            decimal? maxPrecio,
            float? minRating,
            float? maxRating,
            bool? soloVerificados,
            string? disponibilidad,
            string? orden,
            string? ciclo,
            bool? particulares,
            int page,
            int pageSize)
        {
            var query = _context.PerfilesDocentes
                .AsNoTracking()
                .Include(p => p.User)
                .AsQueryable();

            if (!string.IsNullOrEmpty(materia))
            {
                query = query.Where(p => p.DocentesMaterias.Any(dm =>
                    dm.Materia.Name.ToLower().Contains(materia.ToLower())));
            }

            if (!string.IsNullOrEmpty(ubicacion))
            {
                query = query.Where(p => p.Location.ToLower().Contains(ubicacion.ToLower()));
            }

            if (minPrecio.HasValue)
            {
                query = query.Where(p => p.HourlyRate >= minPrecio.Value);
            }

            if (maxPrecio.HasValue)
            {
                query = query.Where(p => p.HourlyRate <= maxPrecio.Value);
            }

            if (minRating.HasValue)
            {
                query = query.Where(p => p.RatingAvg >= minRating.Value);
            }

            if (maxRating.HasValue)
            {
                query = query.Where(p => p.RatingAvg <= maxRating.Value);
            }

            if (soloVerificados == true)
            {
                query = query.Where(p => p.Verified);
            }

            if (!string.IsNullOrEmpty(disponibilidad))
            {
                query = query.Where(p => p.Availability.ToLower().Contains(disponibilidad.ToLower()));
            }

            // Ciclo primario: los niveles/grados se guardan como texto "1" a "7".
            // La lista se arma acá para que EF la traduzca a un IN (...) en SQL.
            string[]? nivelesCiclo = ciclo?.Trim().ToLowerInvariant() switch
            {
                "primer" => new[] { "1", "2", "3" },
                "segundo" => new[] { "4", "5", "6", "7" },
                _ => null
            };

            if (nivelesCiclo != null)
            {
                query = query.Where(p => p.DocentesMaterias.Any(dm =>
                    nivelesCiclo.Contains(dm.Level) || nivelesCiclo.Contains(dm.Materia.Grade)));
            }

            // Particulares: sin membresía activa en ninguna academia oficial (la personal no cuenta)
            if (particulares == true)
            {
                query = query.Where(p => !p.DocentesAcademias.Any(da =>
                    da.IsActive && !da.Academy.IsPersonal));
            }

            query = orden?.ToLower() switch
            {
                "precio" => query.OrderBy(p => p.HourlyRate),
                "nombre" => query.OrderBy(p => p.User.Name),
                _ => query.OrderByDescending(p => p.RatingAvg)
            };

            var total = await query.CountAsync();

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new DocenteDTO
                {
                    Id = p.Id,
                    Nombre = p.User.Name,
                    Foto = p.ProfileImage,
                    Location = p.Location,
                    HourlyRate = p.HourlyRate,
                    RatingAvg = p.RatingAvg,
                    RatingCount = p.RatinCount,
                    Verified = p.Verified,
                    Availability = p.Availability,
                    Materias = p.DocentesMaterias
                        .Select(dm => dm.Materia.Name)
                        .ToList()
                })
                .ToListAsync();

            return new BusquedaDocenteResponseDTO
            {
                Items = items,
                Total = total,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<PerfilDocente?> ObtenerDetallePorIdOUsuarioIdAsync(int id)
        {
            var perfil = await _context.PerfilesDocentes
                .AsNoTracking()
                .Include(p => p.User)
                .Include(p => p.DocentesMaterias)
                    .ThenInclude(dm => dm.Materia)
                .Include(p => p.DocentesAcademias)
                    .ThenInclude(da => da.Academy)
                .FirstOrDefaultAsync(p => p.Id == id);

            perfil ??= await _context.PerfilesDocentes
                .AsNoTracking()
                .Include(p => p.User)
                .Include(p => p.DocentesMaterias)
                    .ThenInclude(dm => dm.Materia)
                .Include(p => p.DocentesAcademias)
                    .ThenInclude(da => da.Academy)
                .FirstOrDefaultAsync(p => p.UserId == id);

            return perfil;
        }

        public async Task<PerfilDocente?> ObtenerPorUserIdAsync(int userId)
        {
            return await _context.PerfilesDocentes
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<bool> ExistePorUserIdAsync(int userId)
        {
            return await _context.PerfilesDocentes
                .AnyAsync(p => p.UserId == userId);
        }

        public async Task<PerfilDocente?> ObtenerPorUserIdConUsuarioAsync(int userId)
        {
            return await _context.PerfilesDocentes
                .AsNoTracking()
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<PerfilDocente?> ObtenerPorUserIdConMateriasAsync(int userId)
        {
            return await _context.PerfilesDocentes
                .AsNoTracking()
                .Include(p => p.DocentesMaterias)
                    .ThenInclude(dm => dm.Materia)
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<List<AcademiaResumenDTO>> ObtenerAcademiasDelDocenteAsync(int perfilId, int userId)
        {
            var academiasExternas = await _context.DocentesAcademias
                .AsNoTracking()
                .Where(da =>
                    da.TeacherId == perfilId &&
                    da.IsActive &&
                    da.Academy != null &&
                    da.Academy.IsActive)
                .Select(da => new AcademiaResumenDTO
                {
                    Id = da.Academy.Id,
                    Name = da.Academy.Name
                })
                .ToListAsync();

            var academiaPersonal = await _context.Academias
                .AsNoTracking()
                .Where(a =>
                    a.ResponsableId == userId &&
                    a.IsPersonal &&
                    a.IsActive)
                .Select(a => new AcademiaResumenDTO
                {
                    Id = a.Id,
                    Name = a.Name
                })
                .ToListAsync();

            return academiasExternas
                .Concat(academiaPersonal)
                .GroupBy(a => a.Id)
                .Select(g => g.First())
                .OrderBy(a => a.Name)
                .ToList();
        }

        public async Task<bool> ExisteMateriaAsync(int materiaId)
        {
            return await _context.Materias
                .AnyAsync(m => m.Id == materiaId);
        }

        public async Task AgregarMateriaAsync(DocenteMateria docenteMateria)
        {
            _context.DocentesMaterias.Add(docenteMateria);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> EliminarMateriaAsync(int perfilId, int materiaId, string nivel)
        {
            var docenteMateria = await _context.DocentesMaterias
                .FirstOrDefaultAsync(dm =>
                    dm.TeacherId == perfilId &&
                    dm.MateriaId == materiaId &&
                    dm.Level == nivel);

            if (docenteMateria == null)
            {
                return false;
            }

            _context.DocentesMaterias.Remove(docenteMateria);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ActualizarPerfilAsync(int userId, ActualizarPerfilDocenteDTO dto)
        {
            var perfil = await _context.PerfilesDocentes
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (perfil == null)
            {
                return false;
            }

            perfil.User.Name = dto.Nombre;
            perfil.User.Phone = dto.Telefono;
            perfil.Credentials = dto.Credenciales;
            perfil.HourlyRate = dto.PrecioPorHora;
            perfil.Location = dto.Ubicacion;
            perfil.Availability = dto.Disponibilidad;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ActualizarPrecioMateriaAsync(int perfilId, int materiaId, decimal hourlyRate)
        {
            var docenteMateria = await _context.DocentesMaterias
                .FirstOrDefaultAsync(dm =>
                    dm.TeacherId == perfilId &&
                    dm.MateriaId == materiaId);

            if (docenteMateria == null)
            {
                return false;
            }

            docenteMateria.HourlyRate = hourlyRate;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> EliminarCuentaAsync(int userId)
        {
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (usuario == null)
            {
                return false;
            }

            var perfil = await _context.PerfilesDocentes
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (perfil != null)
            {
                var membresias = await _context.DocentesAcademias
                    .Where(da => da.TeacherId == perfil.Id)
                    .ToListAsync();

                _context.DocentesAcademias.RemoveRange(membresias);
                _context.PerfilesDocentes.Remove(perfil);
            }

            var academias = await _context.Academias
                .Where(a => a.ResponsableId == userId)
                .ToListAsync();

            foreach (var academia in academias)
            {
                if (academia.IsPersonal)
                {
                    _context.Academias.Remove(academia);
                }
                else
                {
                    academia.ResponsableId = null;
                }
            }

            _context.Usuarios.Remove(usuario);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<Academia?> ObtenerAcademiaPorCodigoAsync(string codigoNormalizado)
        {
            return await _context.Academias
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Code.ToUpper() == codigoNormalizado);
        }

        public async Task<DocenteAcademia?> ObtenerMembresiaAcademiaAsync(int perfilId, int academiaId)
        {
            return await _context.DocentesAcademias
                .AsNoTracking()
                .FirstOrDefaultAsync(da => da.TeacherId == perfilId && da.AcademyId == academiaId);
        }

        public async Task UnirseOReactivarAcademiaAsync(int perfilId, int academiaId)
        {
            var academia = await _context.Academias
                .FirstOrDefaultAsync(a => a.Id == academiaId);

            var membresia = await _context.DocentesAcademias
                .FirstOrDefaultAsync(da => da.TeacherId == perfilId && da.AcademyId == academiaId);

            if (membresia != null)
            {
                membresia.IsActive = true;
                membresia.LeftAt = null;
            }
            else
            {
                _context.DocentesAcademias.Add(new DocenteAcademia
                {
                    TeacherId = perfilId,
                    AcademyId = academiaId,
                    JoinedAt = DateTime.UtcNow,
                    IsActive = true
                });
            }

            if (academia != null && !academia.IsActive)
            {
                academia.IsActive = true;
            }

            await _context.SaveChangesAsync();
        }
    }
}

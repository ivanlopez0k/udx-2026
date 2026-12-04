using Microsoft.EntityFrameworkCore;
using UDX.BD.Datos;
using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public class UsuarioRepositorio : Repositorio<Usuario>, IUsuarioRepositorio
    {
        public UsuarioRepositorio(AppDbContext context) : base(context)
        {
        }

        public async Task<bool> ExisteEmailAsync(string emailNormalizado)
        {
            return await _context.Usuarios
                .AnyAsync(u => u.Email.ToLower() == emailNormalizado);
        }

        public async Task<Usuario?> ObtenerPorEmailAsync(string emailNormalizado)
        {
            return await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email.ToLower() == emailNormalizado);
        }

        public async Task<Academia?> ObtenerAcademiaOficialPorCodigoAsync(string codigoNormalizado)
        {
            return await _context.Academias
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Code.ToUpper() == codigoNormalizado && !a.IsPersonal);
        }

        public async Task<Usuario> RegistrarUsuarioAsync(
            Usuario usuario,
            int? academiaOficialId,
            string? codigoAcademiaGenerado,
            string? hijoName = null)
        {
            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            if (usuario.Role == Usuario.Rol.TEACHER)
            {
                var academiaPersonal = new Academia
                {
                    Name = $"{usuario.Name} Academy",
                    Description = "",
                    Code = codigoAcademiaGenerado ?? "",
                    CreatedAt = DateTime.UtcNow,
                    IsPersonal = true,
                    IsActive = true,
                    ResponsableId = usuario.Id
                };

                _context.Academias.Add(academiaPersonal);
                await _context.SaveChangesAsync();

                var perfil = new PerfilDocente
                {
                    UserId = usuario.Id,
                    Credentials = "",
                    HourlyRate = 0,
                    Location = "",
                    RatingAvg = 0,
                    RatinCount = 0,
                    Availability = "",
                    Verified = false,
                    ProfileImage = ""
                };

                _context.PerfilesDocentes.Add(perfil);
                await _context.SaveChangesAsync();

                _context.DocentesAcademias.Add(new DocenteAcademia
                {
                    TeacherId = perfil.Id,
                    AcademyId = academiaPersonal.Id,
                    JoinedAt = DateTime.UtcNow,
                    IsActive = true
                });

                if (academiaOficialId.HasValue)
                {
                    var academiaOficial = await _context.Academias
                        .FirstOrDefaultAsync(a => a.Id == academiaOficialId.Value);

                    if (academiaOficial != null)
                    {
                        _context.DocentesAcademias.Add(new DocenteAcademia
                        {
                            TeacherId = perfil.Id,
                            AcademyId = academiaOficial.Id,
                            JoinedAt = DateTime.UtcNow,
                            IsActive = true
                        });

                        if (!academiaOficial.IsActive)
                        {
                            academiaOficial.IsActive = true;
                        }
                    }
                }

                await _context.SaveChangesAsync();
            }
            else if (usuario.Role == Usuario.Rol.ACADEMY)
            {
                var academia = new Academia
                {
                    Name = usuario.Name,
                    Description = "",
                    Code = codigoAcademiaGenerado ?? "",
                    CreatedAt = DateTime.UtcNow,
                    IsPersonal = false,
                    IsActive = true,
                    Email = usuario.Email,
                    Phone = usuario.Phone,
                    ResponsableId = usuario.Id
                };

                _context.Academias.Add(academia);
                await _context.SaveChangesAsync();
            }
            else if (usuario.Role == Usuario.Rol.PARENT)
            {
                var hijo = new Hijo
                {
                    Name = !string.IsNullOrWhiteSpace(hijoName) ? hijoName.Trim() : "",
                    Grade = "",
                    ParentId = usuario.Id
                };

                _context.Hijos.Add(hijo);
                await _context.SaveChangesAsync();

                var perfil = new PerfilPadre
                {
                    UserId = usuario.Id,
                    HijoId = hijo.Id,
                    Location = "",
                    Verified = false
                };

                _context.PerfilesPadres.Add(perfil);
                await _context.SaveChangesAsync();
            }

            return usuario;
        }

        public async Task<List<int>> ObtenerIdsMateriasExistentesAsync(List<int> idsMaterias)
        {
            return await _context.Materias
                .AsNoTracking()
                .Where(m => idsMaterias.Contains(m.Id))
                .Select(m => m.Id)
                .ToListAsync();
        }

        public async Task<PerfilDocente> RegistrarDocenteConTransaccionAsync(
            Usuario usuario,
            string zona,
            string codigoAcademiaPersonal,
            List<MateriaRegistroDTO> materias)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                _context.Usuarios.Add(usuario);
                await _context.SaveChangesAsync();

                var academiaPersonal = new Academia
                {
                    Name = $"{usuario.Name} Academy",
                    Description = "",
                    Code = codigoAcademiaPersonal,
                    CreatedAt = DateTime.UtcNow,
                    IsPersonal = true,
                    IsActive = true,
                    ResponsableId = usuario.Id
                };

                _context.Academias.Add(academiaPersonal);

                var perfil = new PerfilDocente
                {
                    UserId = usuario.Id,
                    Credentials = "",
                    HourlyRate = 0,
                    Location = zona,
                    RatingAvg = 0,
                    RatinCount = 0,
                    Availability = "",
                    Verified = false,
                    ProfileImage = ""
                };

                _context.PerfilesDocentes.Add(perfil);
                await _context.SaveChangesAsync();

                _context.DocentesAcademias.Add(new DocenteAcademia
                {
                    TeacherId = perfil.Id,
                    AcademyId = academiaPersonal.Id,
                    JoinedAt = DateTime.UtcNow,
                    IsActive = true
                });

                foreach (var materia in materias)
                {
                    _context.DocentesMaterias.Add(new DocenteMateria
                    {
                        TeacherId = perfil.Id,
                        MateriaId = materia.MateriaId,
                        Level = materia.Nivel.Trim(),
                        HourlyRate = materia.PrecioPorHora
                    });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return perfil;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}

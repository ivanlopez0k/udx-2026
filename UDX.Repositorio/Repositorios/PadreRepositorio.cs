using Microsoft.EntityFrameworkCore;
using UDX.BD.Datos;
using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public class PadreRepositorio : Repositorio<PerfilPadre>, IPadreRepositorio
    {
        public PadreRepositorio(AppDbContext context) : base(context)
        {
        }

        public async Task<PerfilPadre?> SelectByUserIdConDetalleAsync(int userId)
        {
            return await _context.PerfilesPadres
                .AsNoTracking()
                .Include(p => p.User)
                .Include(p => p.Hijo)
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<bool> ActualizarPerfilAsync(int userId, PerfilPadreDTO dto)
        {
            var perfil = await _context.PerfilesPadres
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (perfil == null)
            {
                return false;
            }

            perfil.User.Name = dto.Nombre;
            perfil.User.Phone = dto.Telefono;
            perfil.Location = dto.Ciudad;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ExisteUsuarioAsync(int userId)
        {
            return await _context.Usuarios.AnyAsync(u => u.Id == userId);
        }

        public async Task<bool> ActualizarFotoPerfilAsync(int userId, string rutaFoto)
        {
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (usuario == null)
            {
                return false;
            }

            usuario.FotoPerfil = rutaFoto;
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

            var perfil = await _context.PerfilesPadres
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (perfil != null)
            {
                _context.PerfilesPadres.Remove(perfil);
            }

            var hijos = await _context.Hijos
                .Where(h => h.ParentId == userId)
                .ToListAsync();

            foreach (var hijo in hijos)
            {
                _context.Hijos.Remove(hijo);
            }

            _context.Usuarios.Remove(usuario);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<HijoDTO>> ObtenerHijosAsync(int userId)
        {
            return await _context.Hijos
                .Where(h => h.ParentId == userId)
                .Select(h => new HijoDTO
                {
                    Id = h.Id,
                    Name = h.Name,
                    Grade = h.Grade,
                    ParentId = h.ParentId
                })
                .ToListAsync();
        }

        public async Task<HijoDTO?> AgregarHijoAsync(int userId, HijoCrearDTO dto)
        {
            var hijo = new Hijo
            {
                Name = dto.Name,
                Grade = dto.Grade,
                ParentId = userId
            };

            _context.Hijos.Add(hijo);
            await _context.SaveChangesAsync();

            // El perfil guarda un "hijo principal" para las vistas heredadas.
            // Si el padre todavía no tenía ninguno, lo apuntamos al recién creado.
            var perfil = await _context.PerfilesPadres
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (perfil != null && perfil.HijoId == null)
            {
                perfil.HijoId = hijo.Id;
                await _context.SaveChangesAsync();
            }

            return new HijoDTO
            {
                Id = hijo.Id,
                Name = hijo.Name,
                Grade = hijo.Grade,
                ParentId = hijo.ParentId
            };
        }

        public async Task<bool> ActualizarHijoAsync(int userId, int hijoId, HijoActualizarDTO dto)
        {
            var hijo = await _context.Hijos
                .FirstOrDefaultAsync(h => h.Id == hijoId && h.ParentId == userId);

            if (hijo == null)
            {
                return false;
            }

            hijo.Name = dto.Name;
            hijo.Grade = dto.Grade;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> EliminarHijoAsync(int userId, int hijoId)
        {
            var hijo = await _context.Hijos
                .FirstOrDefaultAsync(h => h.Id == hijoId && h.ParentId == userId);

            if (hijo == null)
            {
                // Si el hijo ya no existe, el DELETE es idempotente (por ejemplo,
                // por un doble clic). Si existe pero es de otro padre, no lo tocamos.
                return !await _context.Hijos.AnyAsync(h => h.Id == hijoId);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Contenidos.HijoId también tiene FK con la regla NO ACTION:
                // hay que borrar el material del hijo antes de borrar al hijo.
                var contenidos = await _context.Contenidos
                    .Where(c => c.HijoId == hijoId)
                    .ToListAsync();

                if (contenidos.Count > 0)
                {
                    // Una clase agendada puede estar usando el material del hijo
                    // (ClasesAgendadas.ContentId también es NO ACTION). Primero se
                    // desvincula el contenido de esas clases y recién después se borra.
                    var contenidoIds = contenidos.Select(c => c.Id).ToList();

                    var clasesConContenido = await _context.ClasesAgendadas
                        .Where(c => c.ContentId != null && contenidoIds.Contains(c.ContentId.Value))
                        .ToListAsync();

                    if (clasesConContenido.Count > 0)
                    {
                        foreach (var clase in clasesConContenido)
                        {
                            clase.ContentId = null;
                        }

                        await _context.SaveChangesAsync();
                    }

                    _context.Contenidos.RemoveRange(contenidos);
                    await _context.SaveChangesAsync();
                }

                var perfilesPadre = await _context.PerfilesPadres
                    .Where(p => p.HijoId == hijoId)
                    .ToListAsync();

                var otroHijoId = await _context.Hijos
                    .Where(h => h.ParentId == hijo.ParentId && h.Id != hijoId)
                    .OrderBy(h => h.Id)
                    .Select(h => (int?)h.Id)
                    .FirstOrDefaultAsync();

                foreach (var perfil in perfilesPadre)
                {
                    perfil.HijoId = otroHijoId;
                }

                // Las solicitudes y clases agendadas también referencian al hijo
                // con FK NO ACTION. Las desvinculamos para conservar el historial
                // sin bloquear la eliminación del hijo.
                var solicitudes = await _context.SolicitudesClases
                    .Where(s => s.HijoId == hijoId)
                    .ToListAsync();

                foreach (var solicitud in solicitudes)
                {
                    solicitud.HijoId = null;
                }

                var clasesAgendadas = await _context.ClasesAgendadas
                    .Where(c => c.HijoId == hijoId)
                    .ToListAsync();

                foreach (var clase in clasesAgendadas)
                {
                    clase.HijoId = null;
                }

                if (solicitudes.Count > 0 || clasesAgendadas.Count > 0)
                {
                    await _context.SaveChangesAsync();
                }

                _context.Hijos.Remove(hijo);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}

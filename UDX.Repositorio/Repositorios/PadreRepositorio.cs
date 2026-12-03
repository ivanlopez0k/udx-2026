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
                .Include(p => p.Hijo)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (perfil == null)
            {
                return false;
            }

            perfil.User.Name = dto.Nombre;
            perfil.User.Phone = dto.Telefono;
            perfil.Location = dto.Ciudad;
            perfil.Hijo.Name = dto.Hijo;
            perfil.Hijo.Grade = dto.Grado;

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

            var hijo = await _context.Hijos
                .FirstOrDefaultAsync(h => h.ParentId == userId);

            if (hijo != null)
            {
                _context.Hijos.Remove(hijo);
            }

            _context.Usuarios.Remove(usuario);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}

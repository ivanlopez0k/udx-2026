using Microsoft.EntityFrameworkCore;
using UDX.BD.Datos;
using UDX.BD.Datos.Entity;

namespace UDX.Repositorio.Repositorios
{
    public class MateriaRepositorio : Repositorio<Materia>, IMateriaRepositorio
    {
        public MateriaRepositorio(AppDbContext context) : base(context)
        {
        }

        public async Task<bool> ExistePorNombreYGradoAsync(string name, string grade, int? excludeId = null)
        {
            var nameLower = name.ToLower();
            var gradeLower = grade.ToLower();

            return await _context.Materias.AnyAsync(m =>
                (!excludeId.HasValue || m.Id != excludeId.Value) &&
                m.Name.ToLower() == nameLower &&
                m.Grade.ToLower() == gradeLower);
        }
    }
}

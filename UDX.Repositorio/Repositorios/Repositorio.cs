using Microsoft.EntityFrameworkCore;
using UDX.BD.Datos;

namespace UDX.Repositorio.Repositorios
{
    public class Repositorio<E> : IRepositorio<E> where E : class, IEntityBase
    {
        protected readonly AppDbContext _context;

        public Repositorio(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Existe(int id)
        {
            return await _context.Set<E>().AnyAsync(x => x.Id == id);
        }

        public async Task<List<E>> Select()
        {
            return await _context.Set<E>().AsNoTracking().ToListAsync();
        }

        public async Task<E?> SelectById(int id)
        {
            return await _context.Set<E>().FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<E> Insert(E entity)
        {
            await _context.Set<E>().AddAsync(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> Update(E entity)
        {
            var existe = await Existe(entity.Id);
            if (!existe)
            {
                return false;
            }

            var entry = _context.Entry(entity);
            if (entry.State == EntityState.Detached)
            {
                entry.State = EntityState.Modified;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> Delete(int id)
        {
            var entity = await SelectById(id);
            if (entity == null)
            {
                return false;
            }

            _context.Set<E>().Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}

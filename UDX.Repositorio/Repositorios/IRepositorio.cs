using UDX.BD.Datos;

namespace UDX.Repositorio.Repositorios
{
    public interface IRepositorio<E> where E : class, IEntityBase
    {
        Task<bool> Existe(int id);
        Task<List<E>> Select();
        Task<E?> SelectById(int id);
        Task<E> Insert(E entity);
        Task<bool> Update(E entity);
        Task<bool> Delete(int id);
    }
}

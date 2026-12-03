using UDX.BD.Datos.Entity;

namespace UDX.Repositorio.Repositorios
{
    public interface IMateriaRepositorio : IRepositorio<Materia>
    {
        Task<bool> ExistePorNombreYGradoAsync(string name, string grade, int? excludeId = null);
    }
}

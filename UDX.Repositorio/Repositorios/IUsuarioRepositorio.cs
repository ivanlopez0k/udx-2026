using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public interface IUsuarioRepositorio : IRepositorio<Usuario>
    {
        Task<bool> ExisteEmailAsync(string emailNormalizado);
        Task<Usuario?> ObtenerPorEmailAsync(string emailNormalizado);
        Task<Academia?> ObtenerAcademiaOficialPorCodigoAsync(string codigoNormalizado);
        Task<Usuario> RegistrarUsuarioAsync(Usuario usuario, int? academiaOficialId, string? codigoAcademiaGenerado, string? hijoName = null);
        Task<List<int>> ObtenerIdsMateriasExistentesAsync(List<int> idsMaterias);
        Task<PerfilDocente> RegistrarDocenteConTransaccionAsync(
            Usuario usuario,
            string zona,
            string codigoAcademiaPersonal,
            List<MateriaRegistroDTO> materias);
    }
}

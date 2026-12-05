using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public interface IPadreRepositorio : IRepositorio<PerfilPadre>
    {
        Task<PerfilPadre?> SelectByUserIdConDetalleAsync(int userId);
        Task<bool> ActualizarPerfilAsync(int userId, PerfilPadreDTO dto);
        Task<bool> ExisteUsuarioAsync(int userId);
        Task<bool> ActualizarFotoPerfilAsync(int userId, string rutaFoto);
        Task<bool> EliminarCuentaAsync(int userId);
        Task<List<HijoDTO>> ObtenerHijosAsync(int userId);
        Task<HijoDTO?> AgregarHijoAsync(int userId, HijoCrearDTO dto);
        Task<bool> ActualizarHijoAsync(int userId, int hijoId, HijoActualizarDTO dto);
        Task<bool> EliminarHijoAsync(int userId, int hijoId);
    }
}

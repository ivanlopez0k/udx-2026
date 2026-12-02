using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public interface IResenaRepositorio : IRepositorio<Resena>
    {
        Task<PerfilDocente?> BuscarPerfilDocenteAsync(int teacherId);
        Task<PerfilPadre?> BuscarPerfilPadrePorUserIdAsync(int userId);
        Task<List<ResenaDetalleDTO>> ObtenerResenasDocenteAsync(int perfilDocenteId);
        Task<bool> YaOpinoAsync(int perfilDocenteId, int authorUserId);
        Task<bool> TieneClaseOSolicitudAceptadaAsync(int perfilPadreId, int perfilDocenteId, int docenteUserId);
        Task<(int Id, float NuevoPromedio, int CantidadResenas)> CrearYRecalcularRatingAsync(Resena entidad, PerfilDocente perfilDocente);
    }
}

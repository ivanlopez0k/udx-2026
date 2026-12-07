using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public enum ResultadoEliminarSolicitud
    {
        Eliminada,
        NoEncontrada,
        TienePagos
    }

    public interface ISolicitudClaseRepositorio : IRepositorio<SolicitudClase>
    {
        Task<PerfilPadre?> ObtenerPerfilPadrePorIdAsync(int parentId);
        Task<PerfilPadre?> ObtenerPerfilPadrePorUserIdAsync(int userId);
        Task<PerfilDocente?> ObtenerPerfilDocentePorIdAsync(int docenteId);
        Task<Hijo?> ObtenerHijoDelPadreAsync(int hijoId, int parentUserId);
        Task<bool> TieneAcademiaActivaAsync(int docenteId);
        Task<bool> ExisteMateriaAsync(int materiaId);
        Task<DocenteMateria?> ObtenerOfertaMateriaAsync(int docenteId, int materiaId, string level);
        Task<Academia?> ObtenerAcademiaActivaPorIdAsync(int academyId);
        Task<bool> PerteneceAAcademiaActivaAsync(int docenteId, int academyId);
        Task<List<SolicitudClaseDTO>> ListarPorDocenteAsync(int docenteId, SolicitudClase.Stat? status = null);
        Task<List<SolicitudClaseDTO>> ListarPorPadreAsync(int parentId);
        Task<SolicitudClase?> ObtenerConDetallePorIdAsync(int id);
        Task<SolicitudClaseDTO?> ObtenerDTOPorIdAsync(int id);
        Task AceptarSolicitudAsync(int solicitudId, int academiaId, ClaseAgendada clase);
        Task RechazarSolicitudAsync(int solicitudId);
        Task<ResultadoEliminarSolicitud> EliminarSolicitudAsync(int solicitudId);
    }
}

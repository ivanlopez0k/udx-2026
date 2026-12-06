using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public interface IDocenteRepositorio : IRepositorio<PerfilDocente>
    {
        Task<BusquedaDocenteResponseDTO> BuscarAsync(
            string? materia,
            string? ubicacion,
            decimal? minPrecio,
            decimal? maxPrecio,
            float? minRating,
            float? maxRating,
            bool? soloVerificados,
            string? disponibilidad,
            string? orden,
            string? ciclo,
            bool? particulares,
            int page,
            int pageSize);

        Task<PerfilDocente?> ObtenerDetallePorIdOUsuarioIdAsync(int id);
        Task<PerfilDocente?> ObtenerPorUserIdAsync(int userId);
        Task<bool> ExistePorUserIdAsync(int userId);
        Task<PerfilDocente?> ObtenerPorUserIdConUsuarioAsync(int userId);
        Task<PerfilDocente?> ObtenerPorUserIdConMateriasAsync(int userId);
        Task<List<AcademiaResumenDTO>> ObtenerAcademiasDelDocenteAsync(int perfilId, int userId);
        Task<bool> ExisteMateriaAsync(int materiaId);
        Task AgregarMateriaAsync(DocenteMateria docenteMateria);
        Task<bool> EliminarMateriaAsync(int perfilId, int materiaId, string nivel);
        Task<bool> ActualizarPerfilAsync(int userId, ActualizarPerfilDocenteDTO dto);
        Task<bool> ActualizarPrecioMateriaAsync(int perfilId, int materiaId, decimal hourlyRate);
        Task<bool> EliminarCuentaAsync(int userId);
        Task<Academia?> ObtenerAcademiaPorCodigoAsync(string codigoNormalizado);
        Task<DocenteAcademia?> ObtenerMembresiaAcademiaAsync(int perfilId, int academiaId);
        Task UnirseOReactivarAcademiaAsync(int perfilId, int academiaId);
    }
}

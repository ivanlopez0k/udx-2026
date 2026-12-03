using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public interface IContenidoRepositorio : IRepositorio<Contenido>
    {
        Task<PerfilDocente?> ObtenerPerfilDocentePorUserIdAsync(int userId);
        Task<bool> EsDocenteDeLaMateriaAsync(int perfilDocenteId, int materiaId);
        Task<bool> EsMiembroActivoDeAcademiaAsync(int perfilDocenteId, int academyId);
        Task<Hijo?> ObtenerHijoPorIdAsync(int hijoId);
        Task<bool> EstaAlumnoInscriptoAsync(int perfilDocenteId, int academyId, int hijoParentId);
        Task<List<ContenidoResponseDTO>> ListarAccesiblesAsync(int userId, string? rol, int? materiaId, int? hijoId, int? academyId);
        Task<Contenido?> ObtenerConDetallePorIdAsync(int id);
        Task<bool> PuedeAccederAsync(int contenidoId, int userId, string? rol);
    }
}

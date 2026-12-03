using UDX.BD.Datos.Entity;
using UDX.Shared.DTOs;

namespace UDX.Repositorio.Repositorios
{
    public interface IAcademiaRepositorio : IRepositorio<Academia>
    {
        Task<PerfilDocente?> ObtenerPerfilDocentePorUserIdAsync(int userId);
        Task<bool> TieneAcademiaOficialAsync(int responsableId);
        Task<Academia> CrearConMembresiaAsync(Academia academia, int perfilDocenteId);
        Task<List<AcademiaDTO>> ListarPublicasActivasAsync();
        Task<Academia?> ObtenerMiAcademiaAsync(int responsableId);
        Task<AcademiaDTO?> ObtenerPublicaPorNombreAsync(string nombre);
        Task<AcademiaDTO?> ObtenerPublicaPorCodigoAsync(string codigo);
        Task<List<DocenteAcademiaDTO>> ObtenerDocentesPorAcademiaAsync(int academiaId);
        Task<Academia?> ObtenerNoPersonalPorIdAsync(int id);
        Task<Usuario?> ObtenerUsuarioPorIdAsync(int userId);
        Task<bool> TieneClasesAgendadasAsync(int academiaId);
        Task<bool> EliminarAcademiaAsync(int id);
    }
}

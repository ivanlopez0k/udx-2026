using UDX.BD.Datos.Entity;

namespace UDX.Repositorio.Repositorios
{
    public enum ResultadoEliminarClase
    {
        Eliminada,
        NoEncontrada,
        TienePagos
    }

    public interface IClaseAgendadaRepositorio : IRepositorio<ClaseAgendada>
    {
        Task<PerfilDocente?> ObtenerPerfilDocentePorIdAsync(int docenteId);
        Task<PerfilPadre?> ObtenerPerfilPadrePorIdAsync(int padreId);
        Task<List<ClaseAgendada>> ObtenerPorDocenteAsync(int docenteId, ClaseAgendada.Stat? status = null);
        Task<List<ClaseAgendada>> ObtenerPorPadreAsync(int padreId, ClaseAgendada.Stat? status = null);
        Task<ClaseAgendada?> ObtenerConDetallePorIdAsync(int id);
        Task<ResultadoEliminarClase> EliminarClaseAsync(int id);
    }
}

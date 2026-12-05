using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using UDX.BD.Datos.Entity;
using UDX.Repositorio.Repositorios;
using UDX.Shared.DTOs;

namespace UDX.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClaseAgendadaController : ControllerBase
{
    private readonly IClaseAgendadaRepositorio _repositorio;

    public ClaseAgendadaController(IClaseAgendadaRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    // GET: api/ClaseAgendada/docente/{docenteId}?status=SCHEDULED (solo DOCENTE ve las suyas)
    [Authorize(Roles = "TEACHER")]
    [HttpGet("docente/{docenteId:int}")]
    public async Task<ActionResult<List<ClaseAgendadaDTO>>> GetByDocente(
        int docenteId,
        [FromQuery] string? status = null)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPerfilDocentePorIdAsync(docenteId);

        if (perfil == null)
            return NotFound("No se encontró el perfil del docente.");

        if (perfil.UserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "No podés ver clases de otro docente.");

        ClaseAgendada.Stat? statusFilter = null;
        if (!string.IsNullOrEmpty(status))
        {
            if (Enum.TryParse<ClaseAgendada.Stat>(status, true, out var parsedStatus))
            {
                statusFilter = parsedStatus;
            }
            else
            {
                return BadRequest("Estado inválido. Valores permitidos: SCHEDULED, COMPLETED, CANCELED, NO_SHOW, REFUNDED");
            }
        }

        var clases = await _repositorio.ObtenerPorDocenteAsync(docenteId, statusFilter);

        var result = clases.Select(MapearDTO).ToList();
        return Ok(result);
    }

    // GET: api/ClaseAgendada/padre/{padreId}?status=SCHEDULED (solo PADRE ve las suyas)
    [Authorize(Roles = "PARENT")]
    [HttpGet("padre/{padreId:int}")]
    public async Task<ActionResult<List<ClaseAgendadaDTO>>> GetByPadre(
        int padreId,
        [FromQuery] string? status = null)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPerfilPadrePorIdAsync(padreId);

        if (perfil == null)
            return NotFound("No se encontró el perfil del padre.");

        if (perfil.UserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "No podés ver clases de otro padre.");

        ClaseAgendada.Stat? statusFilter = null;
        if (!string.IsNullOrEmpty(status))
        {
            if (Enum.TryParse<ClaseAgendada.Stat>(status, true, out var parsedStatus))
            {
                statusFilter = parsedStatus;
            }
            else
            {
                return BadRequest("Estado inválido. Valores permitidos: SCHEDULED, COMPLETED, CANCELED, NO_SHOW, REFUNDED");
            }
        }

        var clases = await _repositorio.ObtenerPorPadreAsync(padreId, statusFilter);

        var result = clases.Select(MapearDTO).ToList();
        return Ok(result);
    }

    // GET: api/ClaseAgendada/{id} (docente o padre propietario)
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClaseAgendadaDTO>> GetById(int id)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var clase = await _repositorio.ObtenerConDetallePorIdAsync(id);

        if (clase == null)
            return NotFound("No se encontró la clase.");

        // Verify ownership: teacher or parent must match authenticated user
        if (clase.Teacher.UserId != userId && clase.Parent.UserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "No podés ver esta clase.");

        return Ok(MapearDTO(clase));
    }

    // DELETE: api/ClaseAgendada/{id} (solo DOCENTE propietario)
    [Authorize(Roles = "TEACHER")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var clase = await _repositorio.ObtenerConDetallePorIdAsync(id);

        if (clase == null)
            return NotFound("No se encontró la clase.");

        if (clase.Teacher.UserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "No podés eliminar clases de otro docente.");

        var resultado = await _repositorio.EliminarClaseAsync(id);

        return resultado switch
        {
            ResultadoEliminarClase.NoEncontrada =>
                NotFound("No se encontró la clase."),
            ResultadoEliminarClase.TienePagos =>
                Conflict("No se puede eliminar la clase porque tiene pagos registrados."),
            _ => NoContent()
        };
    }

    // PUT: api/ClaseAgendada/{id}/estado (solo DOCENTE propietario)
    [Authorize(Roles = "TEACHER")]
    [HttpPut("{id:int}/estado")]
    public async Task<ActionResult<ClaseAgendadaDTO>> ActualizarEstado(
        int id,
        [FromBody] ActualizarEstadoClaseDTO dto)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var clase = await _repositorio.ObtenerConDetallePorIdAsync(id);

        if (clase == null)
            return NotFound("No se encontró la clase.");

        if (clase.Teacher.UserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "No podés modificar clases de otro docente.");

        if (!Enum.TryParse<ClaseAgendada.Stat>(dto.Status, true, out var nuevoEstado))
            return BadRequest("Estado inválido. Valores permitidos: SCHEDULED, COMPLETED, CANCELED, NO_SHOW, REFUNDED");

        // Validate allowed transitions
        if (!TransicionValida(clase.Status, nuevoEstado))
            return BadRequest($"No se puede pasar de {clase.Status} a {nuevoEstado}.");

        clase.Status = nuevoEstado;
        await _repositorio.Update(clase);

        return Ok(MapearDTO(clase));
    }

    private static bool TransicionValida(ClaseAgendada.Stat actual, ClaseAgendada.Stat nuevo)
    {
        return actual switch
        {
            ClaseAgendada.Stat.SCHEDULED =>
                nuevo == ClaseAgendada.Stat.COMPLETED ||
                nuevo == ClaseAgendada.Stat.CANCELED ||
                nuevo == ClaseAgendada.Stat.NO_SHOW,
            ClaseAgendada.Stat.COMPLETED =>
                nuevo == ClaseAgendada.Stat.REFUNDED,
            _ => false // CANCELED, NO_SHOW, REFUNDED are final states
        };
    }

    private static ClaseAgendadaDTO MapearDTO(ClaseAgendada c) => new()
    {
        Id = c.Id,
        ScheduledAt = c.ScheduledAt,
        Duration = c.Duration,
        Status = c.Status.ToString(),
        Price = c.Price,
        Location = c.Location,
        RequestId = c.RequestId,
        ParentId = c.ParentId,
        ParentName = c.Parent?.User?.Name ?? "",
        HijoId = c.HijoId ?? c.Parent?.HijoId ?? 0,
        HijoName = c.Hijo?.Name ?? c.Parent?.Hijo?.Name ?? "",
        TeacherId = c.TeacherId,
        TeacherName = c.Teacher?.User?.Name ?? "",
        SubjectId = c.SubjectId,
        SubjectName = c.Subject?.Name ?? "",
        AcademyId = c.AcademyId,
        AcademyName = c.Academy?.Name ?? ""
    };
}

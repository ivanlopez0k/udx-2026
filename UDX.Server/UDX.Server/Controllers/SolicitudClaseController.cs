using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using UDX.BD.Datos.Entity;
using UDX.Repositorio.Repositorios;
using UDX.Shared.DTOs;

namespace UDX.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SolicitudClaseController : ControllerBase
{
    private readonly ISolicitudClaseRepositorio _repositorio;

    public SolicitudClaseController(ISolicitudClaseRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    // POST: api/SolicitudClase (solo PADRE puede crear)
    [Authorize(Roles = "PARENT")]
    [HttpPost]
    public async Task<ActionResult<SolicitudClaseDTO>> Crear(
        [FromBody] CrearSolicitudDTO dto)
    {
        if (dto.Schedule.UtcDateTime <= DateTime.UtcNow)
            return BadRequest("La fecha de la clase debe ser futura.");

        if (dto.Duration <= 0 || dto.Duration > 4)
            return BadRequest("La duración debe ser de entre 1 y 4 horas.");

        if (string.IsNullOrWhiteSpace(dto.Message))
            return BadRequest("El mensaje es obligatorio.");

        if (string.IsNullOrWhiteSpace(dto.Level))
            return BadRequest("Debés seleccionar un nivel.");

        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var parent = await _repositorio.ObtenerPerfilPadrePorIdAsync(dto.ParentId);

        if (parent == null)
            return BadRequest("No se encontró el perfil del padre.");

        if (parent.UserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "No podés crear solicitudes para otro padre.");

        if (!dto.HijoId.HasValue || dto.HijoId.Value <= 0)
            return BadRequest("Debés seleccionar qué hijo/a tomará la clase.");

        var hijo = await _repositorio.ObtenerHijoDelPadreAsync(
            dto.HijoId.Value,
            parent.UserId);

        if (hijo == null)
            return BadRequest("El hijo seleccionado no pertenece a tu perfil.");

        var docente = await _repositorio.ObtenerPerfilDocentePorIdAsync(dto.DocenteId);

        if (docente == null)
            return BadRequest("No se encontró el perfil del docente.");

        // El docente debe tener al menos una academia activa.
        var tieneAcademiaActiva = await _repositorio.TieneAcademiaActivaAsync(dto.DocenteId);

        if (!tieneAcademiaActiva)
            return BadRequest("El docente no tiene ninguna academia activa.");

        var existeMateria = await _repositorio.ExisteMateriaAsync(dto.MateriaId);

        if (!existeMateria)
            return BadRequest("No se encontró la materia.");

        var ofertaMateria = await _repositorio.ObtenerOfertaMateriaAsync(
            dto.DocenteId,
            dto.MateriaId,
            dto.Level);

        if (ofertaMateria == null)
            return BadRequest("El docente no ofrece esta materia en el nivel seleccionado.");

        if (!Enum.TryParse<ModalidadClase>(
            dto.Modalidad, true, out var modalidad))
        {
            return BadRequest(
                "Modalidad inválida. Valores permitidos: ONLINE, PRESENCIAL");
        }

        var solicitud = new SolicitudClase
        {
            Status = SolicitudClase.Stat.PENDING,
            RequestedAt = DateTime.UtcNow,
            Schedule = dto.Schedule.UtcDateTime,
            Duration = dto.Duration,
            Notes = dto.Notes,
            Message = dto.Message,
            Modalidad = modalidad,
            ParentId = dto.ParentId,
            HijoId = hijo.Id,
            DocenteId = dto.DocenteId,
            MateriaId = dto.MateriaId,
            Level = dto.Level,

            // La academia se seleccionará cuando el docente acepte.
            AcademyId = null
        };

        await _repositorio.Insert(solicitud);

        var result = await _repositorio.ObtenerDTOPorIdAsync(solicitud.Id);

        return CreatedAtAction(
            nameof(GetById),
            new { id = solicitud.Id },
            result);
    }

    // GET: api/SolicitudClase/docente/{docenteId}?status=PENDING
    [Authorize(Roles = "TEACHER")]
    [HttpGet("docente/{docenteId:int}")]
    public async Task<ActionResult<List<SolicitudClaseDTO>>> GetByDocente(
        int docenteId,
        [FromQuery] string? status = null)
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPerfilDocentePorIdAsync(docenteId);

        if (perfil == null)
            return NotFound("No se encontró el perfil del docente.");

        if (perfil.UserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "No podés ver solicitudes de otro docente.");

        SolicitudClase.Stat? statusFilter = null;

        if (!string.IsNullOrEmpty(status))
        {
            if (Enum.TryParse<SolicitudClase.Stat>(
                status, true, out var parsedStatus))
            {
                statusFilter = parsedStatus;
            }
            else
            {
                return BadRequest(
                    "Estado inválido. Valores permitidos: PENDING, ACCEPTED, DECLINED, EXPIRED");
            }
        }

        var result = await _repositorio.ListarPorDocenteAsync(docenteId, statusFilter);

        return Ok(result);
    }

    // GET: api/SolicitudClase/padre
    [Authorize(Roles = "PARENT")]
    [HttpGet("padre")]
    public async Task<ActionResult<List<SolicitudClaseDTO>>> GetByPadre()
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPerfilPadrePorUserIdAsync(userId);

        if (perfil == null)
            return NotFound("No se encontró el perfil del padre.");

        var result = await _repositorio.ListarPorPadreAsync(perfil.Id);

        return Ok(result);
    }

    // GET: api/SolicitudClase/{id}
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<SolicitudClaseDTO>> GetById(int id)
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var solicitud = await _repositorio.ObtenerConDetallePorIdAsync(id);

        if (solicitud == null)
            return NotFound();

        bool esPadre = solicitud.Parent.UserId == userId;
        bool esDocente = solicitud.Docente.UserId == userId;

        if (!esPadre && !esDocente)
            return Forbid();

        var dto = new SolicitudClaseDTO
        {
            Id = solicitud.Id,
            Status = solicitud.Status.ToString(),
            RequestedAt = solicitud.RequestedAt,
            Schedule = solicitud.Schedule,
            Duration = solicitud.Duration,
            Notes = solicitud.Notes,
            Message = solicitud.Message,
            Modalidad = solicitud.Modalidad.ToString(),
            ParentId = solicitud.ParentId,
            ParentName = solicitud.Parent?.User?.Name ?? "",
            HijoId = solicitud.HijoId,
            HijoName = solicitud.Hijo?.Name ?? "",
            DocenteId = solicitud.DocenteId,
            DocenteName = solicitud.Docente?.User?.Name ?? "",
            AcademyId = solicitud.AcademyId,
            AcademyName = solicitud.Academy?.Name ?? "",
            MateriaId = solicitud.MateriaId,
            MateriaName = solicitud.Materia?.Name ?? "",
            Level = solicitud.Level
        };

        return Ok(dto);
    }

    // DELETE: api/SolicitudClase/{id} (padre o docente propietario)
    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var solicitud = await _repositorio.ObtenerConDetallePorIdAsync(id);

        if (solicitud == null)
            return NotFound("No se encontró la solicitud.");

        bool esPadre = solicitud.Parent.UserId == userId;
        bool esDocente = solicitud.Docente.UserId == userId;

        if (!esPadre && !esDocente)
            return Forbid();

        var resultado = await _repositorio.EliminarSolicitudAsync(id);

        return resultado switch
        {
            ResultadoEliminarSolicitud.NoEncontrada =>
                NotFound("No se encontró la solicitud."),
            ResultadoEliminarSolicitud.TienePagos =>
                Conflict("No se puede eliminar la solicitud porque la clase asociada tiene pagos registrados."),
            _ => NoContent()
        };
    }

    // PUT: api/SolicitudClase/{id}/estado
    [Authorize(Roles = "TEACHER")]
    [HttpPut("{id:int}/estado")]
    public async Task<ActionResult<SolicitudClaseDTO>> ActualizarEstado(
        int id,
        [FromBody] ActualizarEstadoSolicitudDTO dto)
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var solicitud = await _repositorio.ObtenerConDetallePorIdAsync(id);

        if (solicitud == null)
            return NotFound("No se encontró la solicitud.");

        if (solicitud.Docente.UserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "No podés modificar solicitudes de otro docente.");

        if (solicitud.Status != SolicitudClase.Stat.PENDING)
            return BadRequest("Solo se pueden modificar solicitudes en estado PENDING.");

        if (!Enum.TryParse<SolicitudClase.Stat>(
            dto.Status, true, out var nuevoEstado) ||
            (nuevoEstado != SolicitudClase.Stat.ACCEPTED &&
             nuevoEstado != SolicitudClase.Stat.DECLINED))
        {
            return BadRequest(
                "Estado inválido. Valores permitidos: ACCEPTED, DECLINED");
        }

        if (nuevoEstado == SolicitudClase.Stat.ACCEPTED)
        {
            if (!dto.AcademyId.HasValue || dto.AcademyId.Value <= 0)
                return BadRequest(
                    "Debés seleccionar una academia para aceptar la solicitud.");

            var academia = await _repositorio.ObtenerAcademiaActivaPorIdAsync(dto.AcademyId.Value);

            if (academia == null)
                return BadRequest("La academia no existe o está inactiva.");

            var perteneceAcademia = await _repositorio.PerteneceAAcademiaActivaAsync(
                solicitud.DocenteId,
                dto.AcademyId.Value);

            if (!perteneceAcademia)
                return BadRequest(
                    "No pertenecés a esa academia o tu vínculo está inactivo.");

            var ofertaMateria = await _repositorio.ObtenerOfertaMateriaAsync(
                solicitud.DocenteId,
                solicitud.MateriaId,
                solicitud.Level);

            if (ofertaMateria == null)
                return BadRequest(
                    "No se encontró la oferta de materia y nivel del docente.");

            var clase = new ClaseAgendada
            {
                ScheduledAt = solicitud.Schedule,
                Duration = solicitud.Duration,
                Status = ClaseAgendada.Stat.SCHEDULED,
                Price = (float)((academia.PricePerHour ?? ofertaMateria.HourlyRate) * solicitud.Duration),
                Location = solicitud.Modalidad == ModalidadClase.ONLINE
                    ? "Online"
                    : solicitud.Docente.Location,
                RequestId = solicitud.Id,
                ParentId = solicitud.ParentId,
                HijoId = solicitud.HijoId,
                TeacherId = solicitud.DocenteId,
                SubjectId = solicitud.MateriaId,
                AcademyId = academia.Id,
                ContentId = null
            };

            await _repositorio.AceptarSolicitudAsync(solicitud.Id, academia.Id, clase);
        }
        else
        {
            await _repositorio.RechazarSolicitudAsync(solicitud.Id);
        }

        var result = await _repositorio.ObtenerDTOPorIdAsync(solicitud.Id);

        return Ok(result);
    }
}

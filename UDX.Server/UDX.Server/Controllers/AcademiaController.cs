using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using UDX.BD.Datos.Entity;
using UDX.Repositorio.Repositorios;
using UDX.Shared.DTOs;

namespace UDX.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AcademiaController : ControllerBase
{
    private readonly IAcademiaRepositorio _repositorio;

    public AcademiaController(IAcademiaRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    // POST: api/Academia (solo TEACHER, máximo una creada por docente)
    [Authorize(Roles = "TEACHER")]
    [HttpPost]
    public async Task<ActionResult<AcademiaDTO>> Crear([FromBody] CrearAcademiaDTO dto)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // Verificar que el usuario tenga PerfilDocente
        var perfilDocente = await _repositorio.ObtenerPerfilDocentePorUserIdAsync(userId);

        if (perfilDocente == null)
            return BadRequest("No se encontró el perfil de docente.");

        // Máximo una academia no-personal creada por este docente
        var yaCreo = await _repositorio.TieneAcademiaOficialAsync(userId);

        if (yaCreo)
            return BadRequest("Ya creaste una academia. Solo se permite una por docente.");

        var academia = new Academia
        {
            Name = dto.Name.Trim(),
            Description = dto.Description.Trim(),
            Code = GenerateAcademyCode(),
            CreatedAt = DateTime.UtcNow,
            IsPersonal = false,
            IsActive = true,
            Location = dto.Location?.Trim(),
            Phone = dto.Phone?.Trim(),
            Email = dto.Email?.Trim(),
            ResponsableId = userId
        };

        await _repositorio.CrearConMembresiaAsync(academia, perfilDocente.Id);

        return CreatedAtAction(nameof(GetById), new { id = academia.Id }, MapearDTO(academia));
    }

    // GET: api/Academia (lista academias activas, no personales)
    [HttpGet]
    public async Task<ActionResult<List<AcademiaDTO>>> GetAll()
    {
        var academias = await _repositorio.ListarPublicasActivasAsync();
        return Ok(academias);
    }

    // GET: api/Academia/mia (academia oficial a cargo del usuario autenticado)
    [Authorize]
    [HttpGet("mia")]
    public async Task<ActionResult<AcademiaDTO>> GetMiAcademia()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var academia = await _repositorio.ObtenerMiAcademiaAsync(userId);

        if (academia == null)
            return NotFound("No tenés una academia a tu cargo.");

        return Ok(MapearDTO(academia));
    }

    // GET: api/Academia/publico/{nombre} (vista pública, sin autenticación - busca por nombre)
    [HttpGet("publico/nombre/{nombre}")]
    public async Task<ActionResult<AcademiaDTO>> GetPublicoPorNombre(string nombre)
    {
        var academia = await _repositorio.ObtenerPublicaPorNombreAsync(nombre);

        if (academia == null)
            return NotFound("Academia no encontrada.");

        return Ok(academia);
    }

    // GET: api/Academia/publico/{codigo} (vista pública, sin autenticación - busca por código)
    [HttpGet("publico/{codigo}")]
    public async Task<ActionResult<AcademiaDTO>> GetPublicoPorCodigo(string codigo)
    {
        var academia = await _repositorio.ObtenerPublicaPorCodigoAsync(codigo);

        if (academia == null)
            return NotFound("Academia no encontrada.");

        return Ok(academia);
    }

    // GET: api/Academia/{id}/docentes (vista pública, sin autenticación)
    [HttpGet("{id:int}/docentes")]
    public async Task<ActionResult<List<DocenteAcademiaDTO>>> GetDocentesPorAcademia(int id)
    {
        var docentes = await _repositorio.ObtenerDocentesPorAcademiaAsync(id);
        return Ok(docentes);
    }

    // GET: api/Academia/{id}
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AcademiaDTO>> GetById(int id)
    {
        var academia = await _repositorio.ObtenerNoPersonalPorIdAsync(id);

        if (academia == null)
            return NotFound("Academia no encontrada.");

        return Ok(MapearDTO(academia));
    }

    // PUT: api/Academia/{id}/precios (solo el responsable, incluye academias personales)
    [Authorize]
    [HttpPut("{id:int}/precios")]
    public async Task<IActionResult> ActualizarPrecios(int id, [FromBody] ActualizarPreciosAcademiaDTO dto)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var academia = await _repositorio.SelectById(id);

        if (academia == null)
            return NotFound("Academia no encontrada.");

        if (academia.ResponsableId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "Solo el responsable puede modificar los precios.");

        // null borra el precio
        academia.PricePerHour = dto.PricePerHour;
        academia.PricePerCourse = dto.PricePerCourse;

        await _repositorio.Update(academia);

        return Ok(MapearDTO(academia));
    }

    // POST: api/Academia/{id}/foto (solo el responsable) - subir foto/logo de la academia
    [Authorize]
    [HttpPost("{id:int}/foto")]
    public async Task<IActionResult> SubirFoto(int id, IFormFile foto)
    {
        if (foto == null || foto.Length == 0)
            return BadRequest("No se recibió ninguna foto.");

        if (foto.Length > 5 * 1024 * 1024)
            return BadRequest("La foto no puede superar los 5 MB.");

        var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(foto.FileName).ToLowerInvariant();
        if (!extensionesPermitidas.Contains(extension))
            return BadRequest("Formato de imagen no permitido.");

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var academia = await _repositorio.SelectById(id);

        if (academia == null)
            return NotFound("Academia no encontrada.");

        if (academia.ResponsableId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "Solo el responsable puede modificar la foto de la academia.");

        var carpeta = Path.Combine(
            Directory.GetCurrentDirectory(),
            "wwwroot",
            "uploads",
            "academias");

        if (!Directory.Exists(carpeta))
            Directory.CreateDirectory(carpeta);

        if (!string.IsNullOrEmpty(academia.Foto))
        {
            var rutaFotoAnterior = Path.Combine(
                Directory.GetCurrentDirectory(),
                academia.Foto.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString()));
            if (System.IO.File.Exists(rutaFotoAnterior))
                System.IO.File.Delete(rutaFotoAnterior);
        }

        var nombreArchivo = $"academia_{id}{extension}";
        var ruta = Path.Combine(carpeta, nombreArchivo);

        using (var stream = new FileStream(ruta, FileMode.Create))
        {
            await foto.CopyToAsync(stream);
        }

        academia.Foto = $"/uploads/academias/{nombreArchivo}";
        await _repositorio.Update(academia);

        return Ok(new
        {
            mensaje = "Foto subida correctamente.",
            foto = academia.Foto
        });
    }

    private string GenerateAcademyCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();

        return new string(
            Enumerable.Range(0, 8)
                .Select(_ => chars[random.Next(chars.Length)])
                .ToArray());
    }

    // PUT: api/Academia/{id} (solo el responsable) - descripción, ubicación, teléfono y mail
    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Editar(
        int id,
        [FromBody] EditarAcademiaDTO dto)
    {
        var (academia, error) = await ObtenerDelResponsable(id);
        if (error != null) return error;

        academia!.Description = dto.Description.Trim();
        academia.Location = dto.Location?.Trim();
        academia.Phone = dto.Phone?.Trim();
        academia.Email = dto.Email?.Trim();

        await _repositorio.Update(academia);

        return Ok(MapearDTO(academia));
    }

    // PUT: api/Academia/{id}/estado (solo el responsable) - activar o desactivar a mano
    [Authorize]
    [HttpPut("{id:int}/estado")]
    public async Task<IActionResult> CambiarEstado(
        int id,
        [FromBody] CambiarEstadoAcademiaDTO dto)
    {
        var (academia, error) = await ObtenerDelResponsable(id);
        if (error != null) return error;

        if (dto.IsActive == null)
            return BadRequest("El campo isActive es obligatorio.");

        academia!.IsActive = dto.IsActive.Value;

        await _repositorio.Update(academia);

        return Ok(MapearDTO(academia));
    }

    // DELETE: api/Academia/{id}/cuenta (solo el responsable)
    [Authorize]
    [HttpDelete("{id:int}/cuenta")]
    public async Task<IActionResult> EliminarCuenta(int id)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var academia = await _repositorio.SelectById(id);

        if (academia == null)
            return NotFound("Academia no encontrada.");

        if (academia.ResponsableId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "Solo el responsable puede eliminar la academia.");

        if (await _repositorio.TieneClasesAgendadasAsync(academia.Id))
            return Conflict("No se puede eliminar la academia porque tiene clases agendadas asociadas.");

        var eliminada = await _repositorio.EliminarAcademiaAsync(academia.Id);
        if (!eliminada)
            return NotFound("Academia no encontrada.");

        return Ok("Academia eliminada correctamente.");
    }

    // PUT: api/Academia/{id}/responsable (solo el responsable actual)
    [Authorize]
    [HttpPut("{id:int}/responsable")]
    public async Task<IActionResult> CambiarResponsable(
        int id,
        [FromBody] CambiarResponsableAcademiaDTO dto)
    {
        var (academia, error) = await ObtenerDelResponsable(id);
        if (error != null) return error;

        var nuevo = await _repositorio.ObtenerUsuarioPorIdAsync(dto.ResponsableId);

        if (nuevo == null)
            return BadRequest("El usuario indicado no existe.");

        if (nuevo.Role != Usuario.Rol.TEACHER && nuevo.Role != Usuario.Rol.ACADEMY)
            return BadRequest("El responsable debe ser un docente o una cuenta de academia.");

        academia!.ResponsableId = nuevo.Id;

        await _repositorio.Update(academia);

        return Ok(MapearDTO(academia));
    }

    // Devuelve la academia si el usuario autenticado es su responsable; si no, el error a devolver.
    private async Task<(Academia? academia, IActionResult? error)> ObtenerDelResponsable(int id)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var academia = await _repositorio.SelectById(id);

        if (academia == null)
            return (null, NotFound("Academia no encontrada."));

        if (academia.ResponsableId != userId)
            return (null, StatusCode(StatusCodes.Status403Forbidden, "Solo el responsable puede editar la academia."));

        if (academia.IsPersonal)
            return (null, BadRequest("No se puede editar una academia personal."));

        return (academia, null);
    }

    private static AcademiaDTO MapearDTO(Academia academia) => new()
    {
        Id = academia.Id,
        Name = academia.Name,
        Description = academia.Description,
        Code = academia.Code,
        CreatedAt = academia.CreatedAt,
        Location = academia.Location,
        Phone = academia.Phone,
        Email = academia.Email,
        Foto = academia.Foto,
        ResponsableId = academia.ResponsableId,
        IsActive = academia.IsActive,
        PricePerHour = academia.PricePerHour,
        PricePerCourse = academia.PricePerCourse
    };
}

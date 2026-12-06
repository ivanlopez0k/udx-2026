using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using UDX.BD.Datos.Entity;
using UDX.Repositorio.Repositorios;
using UDX.Shared.DTOs;

namespace UDX.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocenteController : ControllerBase
{
    private readonly IDocenteRepositorio _repositorio;

    public DocenteController(IDocenteRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    [HttpGet("buscar")]
    public async Task<ActionResult<BusquedaDocenteResponseDTO>> Buscar(
        [FromQuery] string? materia,
        [FromQuery] string? ubicacion,
        [FromQuery] decimal? minPrecio,
        [FromQuery] decimal? maxPrecio,
        [FromQuery] float? minRating,
        [FromQuery] float? maxRating,
        [FromQuery] bool? soloVerificados,
        [FromQuery] string? disponibilidad,
        [FromQuery] string? orden,
        [FromQuery] string? ciclo,
        [FromQuery] bool? particulares,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        pageSize = Math.Min(pageSize, 50);
        if (page < 1) page = 1;

        var resultado = await _repositorio.BuscarAsync(
            materia,
            ubicacion,
            minPrecio,
            maxPrecio,
            minRating,
            maxRating,
            soloVerificados,
            disponibilidad,
            orden,
            ciclo,
            particulares,
            page,
            pageSize);

        return Ok(resultado);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DocenteDetalleDTO>> GetById(int id)
    {
        var perfil = await _repositorio.ObtenerDetallePorIdOUsuarioIdAsync(id);

        if (perfil == null)
            return NotFound();

        var resultado = new DocenteDetalleDTO
        {
            Id = perfil.Id,
            Nombre = perfil.User?.Name,
            Email = perfil.User?.Email,
            Phone = perfil.User?.Phone,
            Credentials = perfil.Credentials,
            Location = perfil.Location,
            RatingAvg = perfil.RatingAvg,
            RatingCount = perfil.RatinCount,
            Verified = perfil.Verified,
            Availability = perfil.Availability,

            // Solo membresías activas en academias oficiales activas: la personal nunca se muestra
            Academias = perfil.DocentesAcademias?
                .Where(da => da.IsActive &&
                             da.Academy != null &&
                             da.Academy.IsActive &&
                             !da.Academy.IsPersonal)
                .Select(da => new AcademiaResumenDTO
                {
                    Id = da.Academy.Id,
                    Name = da.Academy.Name
                }).ToList() ?? new List<AcademiaResumenDTO>(),
            Foto = perfil.ProfileImage,

            Materias = perfil.DocentesMaterias?
                .Select(dm => new MateriaDetalleDTO
                {
                    Id = dm.MateriaId,
                    Name = dm.Materia?.Name,
                    Grade = dm.Materia?.Grade,
                    Category = dm.Materia?.Category,
                    Level = dm.Level,
                    HourlyRate = dm.HourlyRate
                }).ToList() ?? new List<MateriaDetalleDTO>()
        };

        return Ok(resultado);
    }

    [Authorize(Roles = "TEACHER")]
    [HttpGet("perfil")]
    public async Task<IActionResult> ObtenerPerfil()
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPorUserIdConUsuarioAsync(userId);

        if (perfil == null)
            return NotFound("No se encontró el perfil docente.");

        return Ok(new
        {
            Id = perfil.Id,
            Nombre = perfil.User.Name,
            Email = perfil.User.Email,
            Telefono = perfil.User.Phone,
            Credenciales = perfil.Credentials,
            PrecioPorHora = perfil.HourlyRate,
            Ubicacion = perfil.Location,
            Calificacion = perfil.RatingAvg,
            CantidadResenas = perfil.RatinCount,
            Disponibilidad = perfil.Availability,
            Verificado = perfil.Verified,
            Foto = perfil.ProfileImage
        });
    }

    [Authorize(Roles = "TEACHER")]
    [HttpGet("perfil/materias")]
    public async Task<IActionResult> ObtenerMateriasPerfil()
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPorUserIdConMateriasAsync(userId);

        if (perfil == null)
            return NotFound("No se encontró el perfil docente.");

        var materias = perfil.DocentesMaterias.Select(dm => new
        {
            MateriaId = dm.MateriaId,
            Nombre = dm.Materia.Name,
            Grado = dm.Materia.Grade,
            Nivel = dm.Level,
            PrecioPorHora = dm.HourlyRate
        }).ToList();

        return Ok(materias);
    }

    [Authorize(Roles = "TEACHER")]
    [HttpGet("perfil/academias")]
    public async Task<IActionResult> ObtenerAcademiasPerfil()
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPorUserIdAsync(userId);

        if (perfil == null)
            return NotFound("No se encontró el perfil docente.");

        var academias = await _repositorio.ObtenerAcademiasDelDocenteAsync(perfil.Id, userId);

        return Ok(academias);
    }

    [Authorize(Roles = "TEACHER")]
    [HttpPost("perfil/materias")]
    public async Task<IActionResult> AgregarMateriaPerfil(
        AgregarMateriaDocenteDTO dto)
    {
        if (dto.MateriaId <= 0)
            return BadRequest("La materia seleccionada no es válida.");

        if (string.IsNullOrWhiteSpace(dto.Nivel))
            return BadRequest("Tenés que indicar el nivel.");

        if (dto.PrecioPorHora < 0)
            return BadRequest("El precio no puede ser negativo.");

        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPorUserIdConMateriasAsync(userId);

        if (perfil == null)
            return NotFound("No se encontró el perfil docente.");

        var existeMateria = await _repositorio.ExisteMateriaAsync(dto.MateriaId);

        if (!existeMateria)
            return NotFound("La materia seleccionada no existe.");

        var yaExiste = perfil.DocentesMaterias.Any(
            dm => dm.MateriaId == dto.MateriaId
                  && dm.Level == dto.Nivel);

        if (yaExiste)
            return BadRequest("Ya tenés esa materia asociada a ese nivel.");

        var docenteMateria = new DocenteMateria
        {
            TeacherId = perfil.Id,
            MateriaId = dto.MateriaId,
            Level = dto.Nivel,
            HourlyRate = dto.PrecioPorHora
        };

        await _repositorio.AgregarMateriaAsync(docenteMateria);

        return Ok("Materia agregada correctamente a tu perfil.");
    }

    [Authorize(Roles = "TEACHER")]
    [HttpDelete("perfil/materias/{materiaId:int}")]
    public async Task<IActionResult> EliminarMateriaPerfil(
        int materiaId,
        [FromQuery] string nivel)
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPorUserIdAsync(userId);

        if (perfil == null)
            return NotFound("No se encontró el perfil docente.");

        var eliminado = await _repositorio.EliminarMateriaAsync(perfil.Id, materiaId, nivel);

        if (!eliminado)
            return NotFound("La materia no está asociada a tu perfil.");

        return NoContent();
    }

    [Authorize(Roles = "TEACHER")]
    [HttpPost("foto")]
    public async Task<IActionResult> SubirFoto(IFormFile foto)
    {
        if (foto == null || foto.Length == 0)
            return BadRequest("No se recibió ninguna foto.");

        if (foto.Length > 5 * 1024 * 1024)
            return BadRequest("La foto no puede superar los 5 MB.");

        var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };

        var extension = Path.GetExtension(foto.FileName).ToLowerInvariant();

        if (!extensionesPermitidas.Contains(extension))
            return BadRequest("Formato de imagen no permitido.");

        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPorUserIdAsync(userId);

        if (perfil == null)
            return NotFound("No se encontró el perfil docente.");

        var carpeta = Path.Combine(
            Directory.GetCurrentDirectory(),
            "wwwroot",
            "uploads",
            "perfiles");

        if (!Directory.Exists(carpeta))
            Directory.CreateDirectory(carpeta);

        if (!string.IsNullOrEmpty(perfil.ProfileImage))
        {
            var rutaFotoAnterior = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                perfil.ProfileImage
                    .TrimStart('/')
                    .Replace("/", Path.DirectorySeparatorChar.ToString())
            );

            if (System.IO.File.Exists(rutaFotoAnterior))
            {
                System.IO.File.Delete(rutaFotoAnterior);
            }
        }

        var nombreArchivo = $"profesor_{userId}{extension}";

        var ruta = Path.Combine(carpeta, nombreArchivo);

        using (var stream = new FileStream(ruta, FileMode.Create))
        {
            await foto.CopyToAsync(stream);
        }

        perfil.ProfileImage = $"/uploads/perfiles/{nombreArchivo}";

        await _repositorio.Update(perfil);

        return Ok(new
        {
            mensaje = "Foto subida correctamente.",
            foto = perfil.ProfileImage
        });
    }

    [Authorize(Roles = "TEACHER")]
    [HttpGet("foto")]
    public async Task<IActionResult> ObtenerFoto()
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPorUserIdAsync(userId);

        if (perfil == null)
            return NotFound("No se encontró el perfil docente.");

        return Ok(new
        {
            foto = perfil.ProfileImage
        });
    }

    [Authorize(Roles = "TEACHER")]
    [HttpPut("perfil")]
    public async Task<IActionResult> ActualizarPerfil(
        ActualizarPerfilDocenteDTO dto)
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var actualizado = await _repositorio.ActualizarPerfilAsync(userId, dto);

        if (!actualizado)
            return NotFound("No se encontró el perfil docente.");

        return Ok("Perfil actualizado correctamente.");
    }

    [Authorize(Roles = "TEACHER")]
    [HttpPut("materias/precio")]
    public async Task<IActionResult> ActualizarPrecioMateria(
        ActualizarPrecioMateriaDTO dto)
    {
        if (dto.HourlyRate < 0)
            return BadRequest("El precio no puede ser negativo.");

        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPorUserIdAsync(userId);

        if (perfil == null)
            return NotFound("No se encontró el perfil docente.");

        var actualizado = await _repositorio.ActualizarPrecioMateriaAsync(
            perfil.Id,
            dto.MateriaId,
            dto.HourlyRate);

        if (!actualizado)
            return NotFound("No tenés esa materia asociada a tu perfil.");

        return Ok("Precio de la materia actualizado correctamente.");
    }

    [Authorize(Roles = "TEACHER")]
    [HttpDelete("cuenta")]
    public async Task<IActionResult> EliminarCuenta()
    {
        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var eliminada = await _repositorio.EliminarCuentaAsync(userId);

        if (!eliminada)
            return NotFound("No se encontró el usuario.");

        return Ok("Cuenta eliminada correctamente.");
    }

    // POST: api/Docente/academia (unirse a una academia oficial con código)
    [Authorize(Roles = "TEACHER")]
    [HttpPost("academia")]
    public async Task<IActionResult> UnirseAcademia([FromBody] UnirseAcademiaDTO dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Code))
            return BadRequest("El código es obligatorio.");

        var userId = int.Parse(
            User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var perfil = await _repositorio.ObtenerPorUserIdAsync(userId);

        if (perfil == null)
            return NotFound("No se encontró el perfil docente.");

        var codigo = dto.Code.Trim().ToUpper();

        var academia = await _repositorio.ObtenerAcademiaPorCodigoAsync(codigo);

        if (academia == null)
            return BadRequest("Código de academia no válido.");

        if (academia.IsPersonal)
            return BadRequest("No podés unirte a una academia personal.");

        var membresia = await _repositorio.ObtenerMembresiaAcademiaAsync(perfil.Id, academia.Id);

        if (membresia != null && membresia.IsActive)
            return BadRequest("Ya sos miembro activo de esta academia.");

        await _repositorio.UnirseOReactivarAcademiaAsync(perfil.Id, academia.Id);

        return Ok(new
        {
            Mensaje = "Te uniste a la academia.",
            Academia = new AcademiaResumenDTO
            {
                Id = academia.Id,
                Name = academia.Name
            }
        });
    }
}

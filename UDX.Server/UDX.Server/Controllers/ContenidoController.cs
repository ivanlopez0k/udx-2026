using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using System.Security.Claims;
using UDX.BD.Datos.Entity;
using UDX.Repositorio.Repositorios;
using UDX.Server.DTOs;
using UDX.Shared.DTOs;

namespace UDX.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ContenidoController : ControllerBase
    {
        private readonly IContenidoRepositorio _repositorio;
        private readonly IWebHostEnvironment _env;

        public ContenidoController(IContenidoRepositorio repositorio, IWebHostEnvironment env)
        {
            _repositorio = repositorio;
            _env = env;
        }

        // Los archivos se guardan fuera de wwwroot: solo se descargan por GET {id}/archivo.
        private string CarpetaContenidos =>
            Path.Combine(_env.ContentRootPath, "Storage", "contenidos");

        [HttpPost]
        [Authorize(Roles = "TEACHER")]
        public async Task<IActionResult> SubirMaterial([FromForm] ContenidoDTO dto)
        {
            var usuarioId = UsuarioId();

            var perfil = await _repositorio.ObtenerPerfilDocentePorUserIdAsync(usuarioId);

            if (perfil == null)
            {
                return NotFound("No se encontró el perfil docente.");
            }

            var esDocenteDeLaMateria = await _repositorio.EsDocenteDeLaMateriaAsync(perfil.Id, dto.MateriaId);

            if (!esDocenteDeLaMateria)
            {
                return BadRequest("El docente no está asociado a esa materia.");
            }

            var esMiembroActivo = await _repositorio.EsMiembroActivoDeAcademiaAsync(perfil.Id, dto.AcademyId);

            if (!esMiembroActivo)
            {
                return BadRequest("No sos miembro activo de esa academia.");
            }

            var hijo = await _repositorio.ObtenerHijoPorIdAsync(dto.HijoId);

            if (hijo == null)
            {
                return NotFound("No se encontró el alumno.");
            }

            var estaInscripto = await _repositorio.EstaAlumnoInscriptoAsync(perfil.Id, dto.AcademyId, hijo.ParentId);

            if (!estaInscripto)
            {
                return BadRequest("El alumno no está inscripto con vos en esa academia.");
            }

            if (dto.Archivo == null || dto.Archivo.Length == 0)
            {
                return BadRequest("No se recibió ningún archivo.");
            }

            var carpeta = CarpetaContenidos;

            if (!Directory.Exists(carpeta))
            {
                Directory.CreateDirectory(carpeta);
            }

            var extension = Path.GetExtension(dto.Archivo.FileName);
            var nombreArchivo = $"{Guid.NewGuid()}{extension}";
            var ruta = Path.Combine(carpeta, nombreArchivo);

            using (var stream = new FileStream(ruta, FileMode.Create))
            {
                await dto.Archivo.CopyToAsync(stream);
            }

            var contenido = new Contenido
            {
                Title = dto.Title,
                Text = "",
                CreatedAt = DateTime.UtcNow,
                TeacherId = usuarioId,
                ParentId = hijo.ParentId,
                FilePath = nombreArchivo,
                MateriaId = dto.MateriaId,
                HijoId = dto.HijoId,
                AcademyId = dto.AcademyId
            };

            await _repositorio.Insert(contenido);
            return Ok();
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<ActionResult<List<ContenidoResponseDTO>>> Listar(
            [FromQuery] int? materiaId,
            [FromQuery] int? hijoId,
            [FromQuery] int? academyId)
        {
            var lista = await _repositorio.ListarAccesiblesAsync(
                UsuarioId(),
                Rol(),
                materiaId,
                hijoId,
                academyId);

            return Ok(lista);
        }

        [HttpGet("{id}")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<ActionResult<ContenidoResponseDTO>> Obtener(int id)
        {
            var contenido = await _repositorio.ObtenerConDetallePorIdAsync(id);

            if (contenido == null)
            {
                return NotFound("No se encontró el material.");
            }

            if (!await _repositorio.PuedeAccederAsync(contenido.Id, UsuarioId(), Rol()))
            {
                return Forbid();
            }

            return Ok(new ContenidoResponseDTO
            {
                Id = contenido.Id,
                Title = contenido.Title,
                CreatedAt = contenido.CreatedAt,
                MateriaId = contenido.MateriaId,
                MateriaName = contenido.Materia.Name,
                HijoId = contenido.HijoId,
                HijoName = contenido.Hijo.Name,
                AcademyId = contenido.AcademyId,
                AcademyName = contenido.Academy?.Name,
                TeacherName = contenido.Teacher.Name,
                DownloadUrl = $"/api/Contenido/{contenido.Id}/archivo"
            });
        }

        [HttpGet("{id}/archivo")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Descargar(int id)
        {
            var contenido = await _repositorio.SelectById(id);

            if (contenido == null)
            {
                return NotFound("No se encontró el material.");
            }

            if (!await _repositorio.PuedeAccederAsync(contenido.Id, UsuarioId(), Rol()))
            {
                return Forbid();
            }

            // GetFileName evita que un FilePath raro se salga de la carpeta.
            var nombreArchivo = Path.GetFileName(contenido.FilePath ?? "");
            var ruta = Path.Combine(CarpetaContenidos, nombreArchivo);

            if (string.IsNullOrEmpty(nombreArchivo) || !System.IO.File.Exists(ruta))
            {
                return NotFound("No se encontró el archivo.");
            }

            var provider = new FileExtensionContentTypeProvider();
            if (!provider.TryGetContentType(nombreArchivo, out var contentType))
            {
                contentType = "application/octet-stream";
            }

            var nombreDescarga = contenido.Title + Path.GetExtension(nombreArchivo);
            return PhysicalFile(ruta, contentType, nombreDescarga);
        }

        private int UsuarioId() =>
            int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        private string? Rol() =>
            User.FindFirst(ClaimTypes.Role)?.Value;
    }
}

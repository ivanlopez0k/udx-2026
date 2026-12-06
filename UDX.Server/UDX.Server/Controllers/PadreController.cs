using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using UDX.Repositorio.Repositorios;
using UDX.Shared.DTOs;

namespace UDX.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "PARENT")]
    public class PadreController : ControllerBase
    {
        private readonly IPadreRepositorio _repositorio;

        public PadreController(IPadreRepositorio repositorio)
        {
            _repositorio = repositorio;
        }

        [HttpGet("hijos")]
        public async Task<IActionResult> ObtenerHijos()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return Unauthorized();
            
            int id = int.Parse(userId);

            var hijos = await _repositorio.ObtenerHijosAsync(id);
            return Ok(hijos);
        }

        [HttpPost("hijos")]
        public async Task<IActionResult> AgregarHijo(HijoCrearDTO dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return Unauthorized();

            int id = int.Parse(userId);

            var hijo = await _repositorio.AgregarHijoAsync(id, dto);
            return Ok(hijo);
        }

        [HttpPut("hijos/{hijoId:int}")]
        public async Task<IActionResult> ActualizarHijo(int hijoId, HijoActualizarDTO dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return Unauthorized();

            int id = int.Parse(userId);

            var resultado = await _repositorio.ActualizarHijoAsync(id, hijoId, dto);

            if (!resultado)
                return NotFound("No se encontró el hijo.");

            return Ok();
        }

        [HttpDelete("hijos/{hijoId:int}")]
        public async Task<IActionResult> EliminarHijo(int hijoId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return Unauthorized();

            int id = int.Parse(userId);

            var resultado = await _repositorio.EliminarHijoAsync(id, hijoId);

            if (!resultado)
                return NotFound("No se encontró el hijo.");

            return Ok();
        }

        [HttpGet("perfil")]
        public async Task<IActionResult> ObtenerPerfil()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return Unauthorized();

            int id = int.Parse(userId);

            var perfil = await _repositorio.SelectByUserIdConDetalleAsync(id);

            if (perfil == null)
                return NotFound("No se encontró el perfil del padre.");

            return Ok(new
            {
                Nombre = perfil.User.Name,
                Id = perfil.Id,
                Email = perfil.User.Email,
                Telefono = perfil.User.Phone,
                Ciudad = perfil.Location,
                Hijo = perfil.Hijo?.Name ?? "",
                Grado = perfil.Hijo?.Grade ?? "",
                FotoPerfil = perfil.User.FotoPerfil
            });
        }

        [HttpPut("perfil")]
        public async Task<IActionResult> ActualizarPerfil(PerfilPadreDTO dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return Unauthorized();

            int id = int.Parse(userId);

            var actualizado = await _repositorio.ActualizarPerfilAsync(id, dto);

            if (!actualizado)
                return NotFound("No se encontró el perfil del padre.");

            return Ok();
        }

        [Authorize(Roles = "PARENT")]
        [HttpGet("foto")]
        public async Task<IActionResult> ObtenerFoto()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return Unauthorized();

            int id = int.Parse(userId);

            var perfil = await _repositorio.SelectByUserIdConDetalleAsync(id);

            if (perfil == null)
                return NotFound("No se encontró el perfil del padre.");

            return Ok(new
            {
                FotoPerfil = perfil.User.FotoPerfil ?? ""
            });
        }

        [HttpPost("foto")]
        public async Task<IActionResult> SubirFoto(IFormFile foto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return Unauthorized();

            int id = int.Parse(userId);

            var existeUsuario = await _repositorio.ExisteUsuarioAsync(id);

            if (!existeUsuario)
                return NotFound("No se encontró el usuario.");

            if (foto == null || foto.Length == 0)
                return BadRequest("No se recibió ninguna foto.");

            var carpeta = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "uploads",
                "perfiles");

            Directory.CreateDirectory(carpeta);

            var extension = Path.GetExtension(foto.FileName);

            // Nombre único por subida: evita que el navegador reutilice la foto
            // anterior al tener la misma URL (usuario_40.jpg).
            var nombreArchivo = $"usuario_{id}_{Guid.NewGuid():N}{extension}";

            var ruta = Path.Combine(carpeta, nombreArchivo);

            using (var stream = new FileStream(ruta, FileMode.Create))
            {
                await foto.CopyToAsync(stream);
            }

            var rutaFoto = $"/uploads/perfiles/{nombreArchivo}";
            await _repositorio.ActualizarFotoPerfilAsync(id, rutaFoto);

            return Ok(new
            {
                FotoPerfil = rutaFoto
            });
        }

        [HttpDelete("cuenta")]
        public async Task<IActionResult> EliminarCuenta()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return Unauthorized();

            int id = int.Parse(userId);

            var eliminada = await _repositorio.EliminarCuentaAsync(id);

            if (!eliminada)
                return NotFound("No se encontró el usuario.");

            return Ok("Cuenta eliminada correctamente.");
        }
    }
}

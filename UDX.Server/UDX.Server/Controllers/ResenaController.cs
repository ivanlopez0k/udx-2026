using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using UDX.BD.Datos.Entity;
using UDX.Repositorio.Repositorios;
using UDX.Shared.DTOs;

namespace UDX.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ResenaController : ControllerBase
    {
        private readonly IResenaRepositorio _repositorio;

        public ResenaController(IResenaRepositorio repositorio)
        {
            _repositorio = repositorio;
        }

        // GET: api/Resena/docente/{teacherId}
        // Devuelve el listado de reseñas públicas de un docente ordenadas cronológicamente
        [HttpGet("docente/{teacherId:int}")]
        public async Task<ActionResult<List<ResenaDetalleDTO>>> GetResenasDocente(int teacherId)
        {
            var perfil = await _repositorio.BuscarPerfilDocenteAsync(teacherId);

            if (perfil == null)
                return NotFound("No se encontró el docente especificado.");

            var resenas = await _repositorio.ObtenerResenasDocenteAsync(perfil.Id);

            return Ok(resenas);
        }

        // GET: api/Resena/docente/{teacherId}/puede-opinar
        // Valida estrictamente si el usuario actual (PARENT) tiene derecho a dejar una reseña
        [Authorize(Roles = "PARENT")]
        [HttpGet("docente/{teacherId:int}/puede-opinar")]
        public async Task<ActionResult<PuedeOpinarDTO>> PuedeOpinar(int teacherId)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrWhiteSpace(userIdStr) || !int.TryParse(userIdStr, out var userId))
                return Unauthorized();

            var perfilDocente = await _repositorio.BuscarPerfilDocenteAsync(teacherId);

            if (perfilDocente == null)
                return NotFound("No se encontró el docente especificado.");

            var perfilPadre = await _repositorio.BuscarPerfilPadrePorUserIdAsync(userId);

            if (perfilPadre == null)
            {
                return Ok(new PuedeOpinarDTO
                {
                    PuedeOpinar = false,
                    Motivo = "Debés contar con un perfil familiar para poder calificar docentes."
                });
            }

            // 1. Verificar si ya opinó sobre este docente (evita duplicados)
            var yaOpino = await _repositorio.YaOpinoAsync(perfilDocente.Id, userId);

            if (yaOpino)
            {
                return Ok(new PuedeOpinarDTO
                {
                    PuedeOpinar = false,
                    YaOpino = true,
                    Motivo = "Ya dejaste una opinión para este docente."
                });
            }

            // 2. Validación estricta: debe tener una clase agendada o solicitud aceptada con este docente
            var tieneInteraccion = await _repositorio.TieneClaseOSolicitudAceptadaAsync(
                perfilPadre.Id,
                perfilDocente.Id,
                perfilDocente.UserId);

            if (!tieneInteraccion)
            {
                return Ok(new PuedeOpinarDTO
                {
                    PuedeOpinar = false,
                    YaOpino = false,
                    Motivo = "Solo las familias que hayan coordinado o tomado una clase con este docente pueden calificarlo."
                });
            }

            return Ok(new PuedeOpinarDTO
            {
                PuedeOpinar = true,
                YaOpino = false,
                Motivo = string.Empty
            });
        }

        // POST: api/Resena
        // Guarda la reseña y recalcula automáticamente el promedio y conteo del docente
        [Authorize(Roles = "PARENT")]
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] ResenaDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrWhiteSpace(userIdStr) || !int.TryParse(userIdStr, out var userId))
                return Unauthorized();

            var perfilDocente = await _repositorio.BuscarPerfilDocenteAsync(dto.TeacherId);

            if (perfilDocente == null)
                return NotFound("No se encontró el docente especificado.");

            var perfilPadre = await _repositorio.BuscarPerfilPadrePorUserIdAsync(userId);

            if (perfilPadre == null)
                return StatusCode(StatusCodes.Status403Forbidden, "No se encontró el perfil de padre para el usuario actual.");

            // 1. Evitar duplicación de reseñas
            var yaOpino = await _repositorio.YaOpinoAsync(perfilDocente.Id, userId);

            if (yaOpino)
                return BadRequest("Ya dejaste una reseña para este docente.");

            // 2. Validación estricta de negocio: debe existir clase previa o solicitud aceptada
            var tieneInteraccion = await _repositorio.TieneClaseOSolicitudAceptadaAsync(
                perfilPadre.Id,
                perfilDocente.Id,
                perfilDocente.UserId);

            if (!tieneInteraccion)
                return BadRequest("Solo podés calificar a docentes con los que hayas contratado o coordinado una clase.");

            // 3. Crear y guardar la entidad + recalcular promedio y cantidad de opiniones
            var entidad = new Resena
            {
                TeacherId = perfilDocente.Id,
                authorResena = userId,
                Rating = dto.Calificacion,
                Comment = dto.Comentario.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            var (id, nuevoPromedio, cantidad) = await _repositorio.CrearYRecalcularRatingAsync(entidad);

            return Ok(new
            {
                Id = id,
                NuevoPromedio = nuevoPromedio,
                CantidadResenas = cantidad,
                Mensaje = "¡Tu reseña fue publicada con éxito!"
            });
        }
    }
}

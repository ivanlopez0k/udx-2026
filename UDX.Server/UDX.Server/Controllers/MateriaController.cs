using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UDX.BD.Datos.Entity;
using UDX.Repositorio.Repositorios;
using UDX.Shared.DTOs;

namespace UDX.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MateriaController : ControllerBase
    {
        private readonly IMateriaRepositorio _repositorio;

        public MateriaController(IMateriaRepositorio repositorio)
        {
            _repositorio = repositorio;
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerMaterias()
        {
            var materias = await _repositorio.Select();

            var result = materias
                .Select(m => new
                {
                    m.Id,
                    m.Name,
                    m.Grade,
                    m.Category
                })
                .ToList();

            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> CrearMateria(CrearMateriaDTO dto)
        {
            var existe = await _repositorio.ExistePorNombreYGradoAsync(dto.Name, dto.Grade);

            if (existe)
            {
                return Conflict(new { Message = "Ya existe una materia con ese nombre y grado." });
            }

            var materia = new Materia
            {
                Name = dto.Name,
                Grade = dto.Grade,
                Category = dto.Category
            };

            await _repositorio.Insert(materia);

            return Ok(new
            {
                materia.Id,
                materia.Name,
                materia.Grade,
                materia.Category
            });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> EditarMateria(int id, EditarMateriaDTO dto)
        {
            var materia = await _repositorio.SelectById(id);
            if (materia == null)
            {
                return NotFound();
            }

            var duplicada = await _repositorio.ExistePorNombreYGradoAsync(dto.Name, dto.Grade, id);

            if (duplicada)
            {
                return Conflict(new { Message = "Ya existe una materia con ese nombre y grado." });
            }

            materia.Name = dto.Name;
            materia.Grade = dto.Grade;
            materia.Category = dto.Category;
            await _repositorio.Update(materia);

            return NoContent();
        }
    }
}

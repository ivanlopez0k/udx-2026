using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using UDX.BD.Datos.Entity;
using UDX.Repositorio.Repositorios;
using UDX.Server.DTOs;
using UDX.Shared.DTOs;

namespace UDX.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IUsuarioRepositorio _repositorio;
        private readonly IConfiguration _configuration;

        public AuthController(
            IUsuarioRepositorio repositorio,
            IConfiguration configuration)
        {
            _repositorio = repositorio;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDTO dto)
        {
            var email = dto.Email.Trim().ToLower();

            bool existe = await _repositorio.ExisteEmailAsync(email);

            if (existe)
            {
                return BadRequest("Ya existe un usuario con ese email.");
            }

            // ADMIN no se puede registrar: valores no permitidos o inválidos pasan a PARENT.
            var role = dto.Role == Usuario.Rol.PARENT ||
                       dto.Role == Usuario.Rol.TEACHER ||
                       dto.Role == Usuario.Rol.ACADEMY
                ? dto.Role
                : Usuario.Rol.PARENT;

            Academia? academiaOficial = null;

            // Validar código de academia para docentes (nadie se une a una academia personal).
            if (role == Usuario.Rol.TEACHER &&
                !string.IsNullOrWhiteSpace(dto.AcademyCode))
            {
                var codigo = dto.AcademyCode.Trim().ToUpper();

                academiaOficial = await _repositorio.ObtenerAcademiaOficialPorCodigoAsync(codigo);

                if (academiaOficial == null)
                {
                    return BadRequest("Código de academia no válido.");
                }
            }

            var usuario = new Usuario
            {
                Email = email,
                Password = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Name = dto.Name,
                Phone = dto.Phone,
                Role = role,
                CreatedAt = DateTime.UtcNow
            };

            string? codigoAcademia = role == Usuario.Rol.TEACHER || role == Usuario.Rol.ACADEMY
                ? GenerateAcademyCode()
                : null;

            await _repositorio.RegistrarUsuarioAsync(usuario, academiaOficial?.Id, codigoAcademia, dto.HijoName);

            return Ok(usuario);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDTO dto)
        {
            var email = dto.Email.Trim().ToLower();

            var usuario = await _repositorio.ObtenerPorEmailAsync(email);

            if (usuario == null)
            {
                return Unauthorized("No existe una cuenta con ese email.");
            }

            bool passwordValida;

            try
            {
                passwordValida = BCrypt.Net.BCrypt.Verify(
                    dto.Password,
                    usuario.Password);
            }
            catch (BCrypt.Net.SaltParseException)
            {
                // Las contraseñas antiguas en texto plano no se aceptan.
                passwordValida = false;
            }

            if (!passwordValida)
            {
                return Unauthorized("La contraseña es incorrecta.");
            }

            var token = GenerateToken(usuario);

            return Ok(new
            {
                Token = token,
                usuario.Email,
                usuario.Role,
                usuario.Name,
                usuario.FotoPerfil
            });
        }

        [Authorize]
        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok("JWT valido");
        }

        [Authorize]
        [HttpGet("claims")]
        public IActionResult Claims()
        {
            return Ok(User.Claims.Select(c => new
            {
                c.Type,
                c.Value
            }));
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

        private string GenerateToken(Usuario usuario)
        {
            var claims = new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    usuario.Id.ToString()),

                new Claim(
                    ClaimTypes.Email,
                    usuario.Email),

                new Claim(
                    ClaimTypes.Role,
                    usuario.Role.ToString())
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    _configuration["Jwt:Key"]!));

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddHours(2),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler()
                .WriteToken(token);
        }

        [HttpPost("registro-docente")]
        public async Task<IActionResult> RegistrarDocente(RegistroDocenteDTO dto)
        {
            var email = dto.Email.Trim().ToLowerInvariant();

            if (await _repositorio.ExisteEmailAsync(email))
            {
                return BadRequest("Ya existe un usuario con ese correo electrónico.");
            }

            if (dto.Materias == null || dto.Materias.Count == 0)
            {
                return BadRequest("Tenés que seleccionar al menos una materia.");
            }

            if (dto.Materias.Any(m =>
                m.MateriaId <= 0 ||
                string.IsNullOrWhiteSpace(m.Nivel) ||
                m.PrecioPorHora <= 0))
            {
                return BadRequest(
                    "Cada materia debe tener un identificador válido, un nivel y un precio mayor que cero.");
            }

            // Evitar que se repita la misma materia para el mismo nivel.
            bool materiasRepetidas = dto.Materias
                .GroupBy(m => new
                {
                    m.MateriaId,
                    Nivel = m.Nivel.Trim().ToLowerInvariant()
                })
                .Any(g => g.Count() > 1);

            if (materiasRepetidas)
            {
                return BadRequest(
                    "No podés registrar la misma materia dos veces para el mismo nivel.");
            }

            var idsMaterias = dto.Materias
                .Select(m => m.MateriaId)
                .Distinct()
                .ToList();

            var materiasExistentes = await _repositorio.ObtenerIdsMateriasExistentesAsync(idsMaterias);

            if (materiasExistentes.Count != idsMaterias.Count)
            {
                return BadRequest("Una o más materias no existen.");
            }

            try
            {
                var usuario = new Usuario
                {
                    Name = dto.Name.Trim(),
                    Email = email,
                    Phone = "",
                    Password = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                    Role = Usuario.Rol.TEACHER,
                    CreatedAt = DateTime.UtcNow
                };

                var perfil = await _repositorio.RegistrarDocenteConTransaccionAsync(
                    usuario,
                    dto.Zona.Trim(),
                    GenerateAcademyCode(),
                    dto.Materias);

                return Ok(new
                {
                    mensaje = "La cuenta docente se creó correctamente.",
                    usuario.Email,
                    usuario.Name,
                    zona = perfil.Location,
                    materiasRegistradas = dto.Materias.Count
                });
            }
            catch
            {
                return StatusCode(
                    500,
                    "No se pudo completar el registro docente. No se guardaron los cambios.");
            }
        }
    }
}

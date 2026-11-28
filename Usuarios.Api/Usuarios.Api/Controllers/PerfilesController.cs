using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Usuarios.Api.Data;
using Usuarios.Api.DTOs;
using Usuarios.Api.Models;

namespace Usuarios.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PerfilesController : ControllerBase
    {
        private readonly UsuariosDBContext _context;
        private readonly IWebHostEnvironment _environment;

        public PerfilesController(UsuariosDBContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [HttpPost]
        public async Task<IActionResult> CrearPerfil([FromBody] CrearPerfilDto dto)
        {
            // En entorno Development, permite demostrar el Caso 14 (latencia superior al Timeout de 5s de HttpClient)
            if (_environment.IsDevelopment() &&
                string.Equals(dto.Email, "timeout.test@distribuida.com", StringComparison.OrdinalIgnoreCase))
            {
                await Task.Delay(TimeSpan.FromSeconds(7), HttpContext.RequestAborted);
            }

            if (await _context.PerfilesUsuarios.AnyAsync(p => p.UsuarioId == dto.UsuarioId))
            {
                return BadRequest(new { mensaje = "El perfil para este usuario ya existe." });
            }

            var perfil = new PerfilUsuario
            {
                PerfilId = Guid.NewGuid(),
                UsuarioId = dto.UsuarioId,
                Nombre = dto.Nombre,
                Apellido = dto.Apellido,
                Email = dto.Email,
                Telefono = dto.Telefono,
                FechaRegistro = DateTime.UtcNow
            };

            _context.PerfilesUsuarios.Add(perfil);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(ObtenerPerfilPorUsuarioId), new { id = perfil.UsuarioId }, new PerfilDetalleDto
            {
                PerfilId = perfil.PerfilId,
                UsuarioId = perfil.UsuarioId,
                Nombre = perfil.Nombre,
                Apellido = perfil.Apellido,
                Email = perfil.Email,
                Telefono = perfil.Telefono,
                FechaRegistro = perfil.FechaRegistro
            });
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> ObtenerMiPerfil()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var usuarioId))
            {
                return Unauthorized(new { mensaje = "Token no contiene identificador valido." });
            }

            var perfil = await _context.PerfilesUsuarios.FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);
            if (perfil == null)
            {
                return NotFound(new { mensaje = "Perfil no encontrado." });
            }

            return Ok(new PerfilDetalleDto
            {
                PerfilId = perfil.PerfilId,
                UsuarioId = perfil.UsuarioId,
                Nombre = perfil.Nombre,
                Apellido = perfil.Apellido,
                Email = perfil.Email,
                Telefono = perfil.Telefono,
                FechaRegistro = perfil.FechaRegistro
            });
        }

        [HttpGet("{id:guid}")]
        [Authorize]
        public async Task<IActionResult> ObtenerPerfilPorUsuarioId(Guid id)
        {
            // Validacion de propiedad de recurso: Cliente solo puede ver su propio perfil
            if (!TieneAccesoAlPerfil(id))
            {
                return StatusCode(StatusCodes.Status403Forbidden,
                    new { mensaje = "Acceso denegado: no tiene autorizacion para consultar perfiles ajenos." });
            }

            var perfil = await _context.PerfilesUsuarios.FirstOrDefaultAsync(p => p.UsuarioId == id);
            if (perfil == null)
            {
                return NotFound(new { mensaje = "Perfil no encontrado." });
            }

            return Ok(new PerfilDetalleDto
            {
                PerfilId = perfil.PerfilId,
                UsuarioId = perfil.UsuarioId,
                Nombre = perfil.Nombre,
                Apellido = perfil.Apellido,
                Email = perfil.Email,
                Telefono = perfil.Telefono,
                FechaRegistro = perfil.FechaRegistro
            });
        }

        [HttpPut("{id:guid}")]
        [Authorize]
        public async Task<IActionResult> ActualizarPerfil(Guid id, [FromBody] ActualizarPerfilDto dto)
        {
            // Validacion de propiedad de recurso: Cliente solo puede modificar su propio perfil
            if (!TieneAccesoAlPerfil(id))
            {
                return StatusCode(StatusCodes.Status403Forbidden,
                    new { mensaje = "Acceso denegado: no tiene autorizacion para modificar perfiles ajenos." });
            }

            var perfil = await _context.PerfilesUsuarios.FirstOrDefaultAsync(p => p.UsuarioId == id);
            if (perfil == null)
            {
                return NotFound(new { mensaje = "Perfil no encontrado." });
            }

            perfil.Nombre = dto.Nombre;
            perfil.Apellido = dto.Apellido;
            perfil.Telefono = dto.Telefono;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Perfil actualizado exitosamente.",
                perfil = new PerfilDetalleDto
                {
                    PerfilId = perfil.PerfilId,
                    UsuarioId = perfil.UsuarioId,
                    Nombre = perfil.Nombre,
                    Apellido = perfil.Apellido,
                    Email = perfil.Email,
                    Telefono = perfil.Telefono,
                    FechaRegistro = perfil.FechaRegistro
                }
            });
        }

        private bool TieneAccesoAlPerfil(Guid usuarioIdObjetivo)
        {
            var currentRole = User.FindFirstValue(ClaimTypes.Role);
            if (string.Equals(currentRole, "Administrador", StringComparison.Ordinal))
            {
                return true;
            }

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return Guid.TryParse(currentUserId, out var parsedId) && parsedId == usuarioIdObjetivo;
        }

        [HttpGet]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> ListarTodos()
        {
            var perfiles = await _context.PerfilesUsuarios
                .Select(p => new PerfilDetalleDto
                {
                    PerfilId = p.PerfilId,
                    UsuarioId = p.UsuarioId,
                    Nombre = p.Nombre,
                    Apellido = p.Apellido,
                    Email = p.Email,
                    Telefono = p.Telefono,
                    FechaRegistro = p.FechaRegistro
                })
                .ToListAsync();

            return Ok(perfiles);
        }
    }
}

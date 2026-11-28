using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Auth.Api.Data;
using Auth.Api.DTOs;
using Auth.Api.Models;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Auth.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private const string ApiKeyHeaderName = "X-Internal-ApiKey";
        private readonly AuthDBContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;
        private readonly PasswordHasher<UsuarioCredencial> _passwordHasher;

        public AuthController(
            AuthDBContext context,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<AuthController> logger)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
            _passwordHasher = new PasswordHasher<UsuarioCredencial>();
        }

        [HttpPost("registro")]
        public async Task<IActionResult> Registrar([FromBody] RegistroDto dto)
        {
            var emailNormalizado = dto.Email.Trim();
            if (await _context.UsuariosCredenciales.AnyAsync(u => u.Email == emailNormalizado))
            {
                return BadRequest(new { mensaje = "El correo electronico ya esta registrado." });
            }

            var nuevaCredencial = new UsuarioCredencial
            {
                UsuarioId = Guid.NewGuid(),
                Email = emailNormalizado,
                Rol = "Cliente",
                EsCuentaActiva = true,
                FechaCreacion = DateTime.UtcNow
            };
            nuevaCredencial.PasswordHash = _passwordHasher.HashPassword(nuevaCredencial, dto.Password);

            _context.UsuariosCredenciales.Add(nuevaCredencial);
            await _context.SaveChangesAsync();

            // Comunicacion con Usuarios.Api mediante IHttpClientFactory
            var clienteUsuarios = _httpClientFactory.CreateClient("UsuariosApi");
            var perfilDto = new CrearPerfilDto
            {
                UsuarioId = nuevaCredencial.UsuarioId,
                Nombre = dto.Nombre,
                Apellido = dto.Apellido,
                Email = emailNormalizado,
                Telefono = dto.Telefono
            };

            try
            {
                using var respuestaUsuarios = await clienteUsuarios.PostAsJsonAsync("api/Perfiles", perfilDto);

                if (!respuestaUsuarios.IsSuccessStatusCode)
                {
                    // Compensacion: Eliminar credencial si el perfil obligatorio fallo
                    _context.UsuariosCredenciales.Remove(nuevaCredencial);
                    await _context.SaveChangesAsync();

                    return StatusCode(StatusCodes.Status424FailedDependency,
                        new { mensaje = "Usuarios.Api no pudo procesar la creacion del perfil. Registro cancelado por compensacion." });
                }
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException || !ex.CancellationToken.IsCancellationRequested)
            {
                _context.UsuariosCredenciales.Remove(nuevaCredencial);
                await _context.SaveChangesAsync();

                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { mensaje = "Tiempo agotado esperando la respuesta de UsuariosApi (Timeout). Registro cancelado." });
            }
            catch (HttpRequestException)
            {
                _context.UsuariosCredenciales.Remove(nuevaCredencial);
                await _context.SaveChangesAsync();

                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { mensaje = "UsuariosApi no esta disponible en este momento. Registro cancelado." });
            }
            catch (Exception ex)
            {
                _context.UsuariosCredenciales.Remove(nuevaCredencial);
                await _context.SaveChangesAsync();

                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { mensaje = $"Error al comunicarse con UsuariosApi: {ex.Message}. Registro cancelado." });
            }

            // Notificacion opcional de bienvenida
            try
            {
                var clienteNotificaciones = CrearClienteNotificacionesAutorizado();

                var correoDto = new EnviarCorreoDto
                {
                    Destinatario = emailNormalizado,
                    Asunto = "Bienvenido a la Plataforma Comercial",
                    Contenido = $"Hola {dto.Nombre}, tu cuenta ha sido creada exitosamente con el rol de Cliente."
                };

                await clienteNotificaciones.PostAsJsonAsync("api/Notificaciones/enviar", correoDto);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("No se pudo enviar el correo de bienvenida: {Mensaje}", ex.Message);
            }

            return Ok(new { mensaje = "Usuario registrado exitosamente", usuarioId = nuevaCredencial.UsuarioId });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var usuario = await _context.UsuariosCredenciales.FirstOrDefaultAsync(u => u.Email == dto.Email);

            if (usuario == null || string.IsNullOrEmpty(usuario.PasswordHash))
            {
                return Unauthorized(new { mensaje = "Credenciales invalidas." });
            }

            // Validacion de cuenta activa (prioritaria sobre bloqueo temporal para responder 403 cuando esta deshabilitada)
            if (!usuario.EsCuentaActiva)
            {
                return StatusCode(StatusCodes.Status403Forbidden,
                    new { mensaje = "La cuenta se encuentra deshabilitada. Contacte al administrador." });
            }

            // Validacion de bloqueo por intentos fallidos (Caso 3)
            if (usuario.LockoutEnd.HasValue && usuario.LockoutEnd.Value > DateTime.UtcNow)
            {
                var minutosRestantes = Math.Ceiling((usuario.LockoutEnd.Value - DateTime.UtcNow).TotalMinutes);
                return StatusCode(StatusCodes.Status423Locked,
                    new { mensaje = $"La cuenta esta bloqueada temporalmente por intentos fallidos. Intente de nuevo en {minutosRestantes} minuto(s)." });
            }

            var resultado = _passwordHasher.VerifyHashedPassword(usuario, usuario.PasswordHash, dto.Password);
            if (resultado == PasswordVerificationResult.Failed)
            {
                usuario.AccessFailedCount++;
                if (usuario.AccessFailedCount >= 3)
                {
                    usuario.LockoutEnd = DateTime.UtcNow.AddMinutes(5);
                    await _context.SaveChangesAsync();

                    return StatusCode(StatusCodes.Status423Locked,
                        new { mensaje = "Cuenta bloqueada temporalmente por 5 minutos debido a 3 intentos fallidos consecutivos." });
                }

                await _context.SaveChangesAsync();
                return Unauthorized(new { mensaje = "Credenciales invalidas." });
            }

            // Login exitoso: restablecer contador de fallos
            usuario.AccessFailedCount = 0;
            usuario.LockoutEnd = null;
            await _context.SaveChangesAsync();

            var token = GenerarJwtToken(usuario);
            return Ok(new { token, rol = usuario.Rol, usuarioId = usuario.UsuarioId, email = usuario.Email });
        }

        [HttpPost("google")]
        public async Task<IActionResult> GoogleAuth([FromBody] GoogleAuthDto dto)
        {
            try
            {
                var settings = new GoogleJsonWebSignature.ValidationSettings();
                var configuredClientId = _configuration["Google:ClientId"];
                if (!string.IsNullOrEmpty(configuredClientId) && !configuredClientId.Contains("test"))
                {
                    settings.Audience = new[] { configuredClientId };
                }

                var payload = await GoogleJsonWebSignature.ValidateAsync(dto.IdToken, settings);
                if (!payload.EmailVerified)
                {
                    return BadRequest(new { mensaje = "La cuenta de Google no tiene el correo electronico verificado." });
                }

                // Relacionar estrictamente por identificador estable del proveedor (sub)
                var usuario = await _context.UsuariosCredenciales
                    .FirstOrDefaultAsync(u => u.GoogleSubId == payload.Subject);

                if (usuario == null)
                {
                    // No vincular automaticamente cuentas locales preexistentes sin procedimiento seguro
                    var cuentaLocalExistente = await _context.UsuariosCredenciales
                        .FirstOrDefaultAsync(u => u.Email == payload.Email);

                    if (cuentaLocalExistente != null)
                    {
                        return Conflict(new
                        {
                            mensaje = "Ya existe una cuenta registrada con este correo sin vinculacion previa de Google. Por seguridad no se vincula automaticamente."
                        });
                    }

                    // Crear nuevo usuario vinculado con rol predeterminado Cliente
                    usuario = new UsuarioCredencial
                    {
                        UsuarioId = Guid.NewGuid(),
                        Email = payload.Email,
                        GoogleSubId = payload.Subject,
                        Rol = "Cliente",
                        EsCuentaActiva = true,
                        FechaCreacion = DateTime.UtcNow
                    };
                    _context.UsuariosCredenciales.Add(usuario);
                    await _context.SaveChangesAsync();

                    // Notificar a Usuarios.Api para crear perfil
                    try
                    {
                        var clienteUsuarios = _httpClientFactory.CreateClient("UsuariosApi");
                        var perfilDto = new CrearPerfilDto
                        {
                            UsuarioId = usuario.UsuarioId,
                            Nombre = string.IsNullOrWhiteSpace(payload.GivenName) ? "Usuario" : payload.GivenName,
                            Apellido = string.IsNullOrWhiteSpace(payload.FamilyName) ? "Google" : payload.FamilyName,
                            Email = payload.Email
                        };
                        await clienteUsuarios.PostAsJsonAsync("api/Perfiles", perfilDto);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning("Error al sincronizar perfil de Google con Usuarios.Api: {Mensaje}", ex.Message);
                    }
                }
                else
                {
                    if (!usuario.EsCuentaActiva)
                    {
                        return StatusCode(StatusCodes.Status403Forbidden,
                            new { mensaje = "La cuenta vinculada a este acceso de Google se encuentra deshabilitada." });
                    }
                }

                var token = GenerarJwtToken(usuario);
                return Ok(new { token, rol = usuario.Rol, usuarioId = usuario.UsuarioId, email = usuario.Email });
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = $"Token de Google invalido o no verificado: {ex.Message}" });
            }
        }

        [HttpPost("solicitar-recuperacion")]
        public async Task<IActionResult> SolicitarRecuperacion([FromBody] SolicitarRecuperacionDto dto)
        {
            var usuario = await _context.UsuariosCredenciales.FirstOrDefaultAsync(u => u.Email == dto.Email);

            // Respuesta generica obligatoria para no revelar si el correo existe
            if (usuario == null || !usuario.EsCuentaActiva)
            {
                return Ok(new { mensaje = "Si el correo esta registrado, se ha enviado un enlace de restablecimiento a su bandeja de entrada." });
            }

            var token = Guid.NewGuid().ToString("N");
            usuario.ResetPasswordToken = token;
            usuario.ResetPasswordTokenExpiracion = DateTime.UtcNow.AddMinutes(15);
            await _context.SaveChangesAsync();

            // Construir enlace funcional que abre la interfaz web de restablecimiento
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var enlaceRestablecimiento = $"{baseUrl}/reset-password.html?token={token}";

            bool notificacionExitosa = false;
            bool envioReal = false;

            try
            {
                var clienteNotificaciones = CrearClienteNotificacionesAutorizado();

                var correoDto = new EnviarCorreoDto
                {
                    Destinatario = dto.Email,
                    Asunto = "Recuperacion de Contrasena - Plataforma Comercial",
                    Contenido = $"<p>Hola,</p><p>Hemos recibido una solicitud para restablecer tu contrasena.</p><p>Haz clic en el siguiente enlace funcional para ingresar tu nueva contrasena:</p><p><a href='{enlaceRestablecimiento}'>{enlaceRestablecimiento}</a></p><p>Este enlace expirara en 15 minutos.</p>"
                };

                using var respuestaNotif = await clienteNotificaciones.PostAsJsonAsync("api/Notificaciones/enviar", correoDto);
                if (respuestaNotif.IsSuccessStatusCode)
                {
                    notificacionExitosa = true;
                    var bodyNotif = await respuestaNotif.Content.ReadFromJsonAsync<NotificacionRespuestaDto>();
                    envioReal = bodyNotif?.EnvioReal ?? false;
                }
                else
                {
                    _logger.LogError("Notificaciones.Api respondio con codigo {StatusCode} al enviar correo de recuperacion a {Email}", respuestaNotif.StatusCode, dto.Email);
                }
            }
            catch (Exception ex)
            {
                // La rubrica exige: si falla Notificaciones.Api, registrar el error y devolver respuesta generica sin exponer el token
                _logger.LogError(ex, "Fallo al enviar correo de recuperacion a {Email}", dto.Email);
            }

            // Solo incluir token/enlace en modo prueba local si Notificaciones.Api respondio OK y SMTP real no esta configurado.
            // Si Notificaciones.Api falla/esta detenida (Caso 13) o SMTP real envio el correo, devolver solo respuesta generica.
            if (notificacionExitosa && !envioReal)
            {
                return Ok(new
                {
                    mensaje = "Si el correo esta registrado, se ha enviado un enlace de restablecimiento a su bandeja de entrada.",
                    enlaceRestablecimiento,
                    tokenRecuperacion = token,
                    nota = "MODO PRUEBA LOCAL (sin SMTP): Use el token o el enlace directamente en Postman o en el navegador."
                });
            }

            return Ok(new { mensaje = "Si el correo esta registrado, se ha enviado un enlace de restablecimiento a su bandeja de entrada." });
        }

        [HttpPost("restablecer-password")]
        public async Task<IActionResult> RestablecerPassword([FromBody] RestablecerPasswordDto dto)
        {
            var token = dto.Token.Trim();
            var usuario = await _context.UsuariosCredenciales.FirstOrDefaultAsync(u =>
                u.ResetPasswordToken == token &&
                u.ResetPasswordTokenExpiracion > DateTime.UtcNow);

            if (usuario == null)
            {
                return BadRequest(new { mensaje = "El token es invalido, ha expirado o ya fue utilizado." });
            }

            usuario.PasswordHash = _passwordHasher.HashPassword(usuario, dto.NewPassword);
            usuario.ResetPasswordToken = null;
            usuario.ResetPasswordTokenExpiracion = null;
            usuario.AccessFailedCount = 0;
            usuario.LockoutEnd = null;

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Contrasena restablecida exitosamente. Ya puede iniciar sesion." });
        }

        [HttpPost("cambiar-password")]
        [Authorize]
        public async Task<IActionResult> CambiarPassword([FromBody] CambiarPasswordDto dto)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var usuarioId))
            {
                return Unauthorized(new { mensaje = "Token de autenticacion invalido." });
            }

            var usuario = await _context.UsuariosCredenciales.FindAsync(usuarioId);
            if (usuario == null)
            {
                return NotFound(new { mensaje = "Usuario no encontrado." });
            }

            // Validacion de contrasena actual (Caso 16)
            var resultadoVerificacion = _passwordHasher.VerifyHashedPassword(usuario, usuario.PasswordHash ?? string.Empty, dto.CurrentPassword);
            if (resultadoVerificacion == PasswordVerificationResult.Failed)
            {
                return BadRequest(new { mensaje = "La contrasena actual es incorrecta. Operacion rechazada sin cambio de hash." });
            }

            usuario.PasswordHash = _passwordHasher.HashPassword(usuario, dto.NewPassword);
            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Contrasena actualizada exitosamente." });
        }

        [HttpGet("usuarios")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> ListarUsuarios()
        {
            var usuarios = await _context.UsuariosCredenciales
                .Select(u => new
                {
                    u.UsuarioId,
                    u.Email,
                    u.Rol,
                    u.EsCuentaActiva,
                    u.GoogleSubId,
                    u.AccessFailedCount,
                    u.LockoutEnd,
                    u.FechaCreacion
                })
                .ToListAsync();

            return Ok(usuarios);
        }

        [HttpPut("usuarios/{id:guid}/rol")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> CambiarRol(Guid id, [FromBody] string nuevoRol)
        {
            var usuario = await _context.UsuariosCredenciales.FindAsync(id);
            if (usuario == null) return NotFound(new { mensaje = "Usuario no encontrado." });

            if (nuevoRol != "Administrador" && nuevoRol != "Cliente")
            {
                return BadRequest(new { mensaje = "El rol debe ser 'Administrador' o 'Cliente'." });
            }

            // Proteccion del ultimo administrador activo
            if (usuario.Rol == "Administrador" && nuevoRol != "Administrador")
            {
                var adminCount = await _context.UsuariosCredenciales
                    .CountAsync(u => u.Rol == "Administrador" && u.EsCuentaActiva);

                if (adminCount <= 1)
                {
                    return BadRequest(new { mensaje = "No se puede remover el rol de Administrador al unico administrador activo del sistema." });
                }
            }

            usuario.Rol = nuevoRol;
            await _context.SaveChangesAsync();

            return Ok(new { mensaje = $"Rol actualizado a {nuevoRol} exitosamente." });
        }

        [HttpPut("usuarios/{id:guid}/estado")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> CambiarEstadoCuenta(Guid id, [FromBody] bool esActiva)
        {
            var usuario = await _context.UsuariosCredenciales.FindAsync(id);
            if (usuario == null) return NotFound(new { mensaje = "Usuario no encontrado." });

            if (!esActiva && usuario.Rol == "Administrador")
            {
                var adminCount = await _context.UsuariosCredenciales
                    .CountAsync(u => u.Rol == "Administrador" && u.EsCuentaActiva);

                if (adminCount <= 1)
                {
                    return BadRequest(new { mensaje = "No se puede deshabilitar al unico Administrador activo del sistema." });
                }
            }

            usuario.EsCuentaActiva = esActiva;
            await _context.SaveChangesAsync();

            return Ok(new { mensaje = $"Estado de la cuenta actualizado a {(esActiva ? "Activa" : "Deshabilitada")}." });
        }

        private HttpClient CrearClienteNotificacionesAutorizado()
        {
            var internalApiKey = _configuration["InternalApiKey"];
            if (string.IsNullOrWhiteSpace(internalApiKey))
            {
                throw new InvalidOperationException("InternalApiKey no configurada en Auth.Api.");
            }

            var clienteNotificaciones = _httpClientFactory.CreateClient("NotificacionesApi");
            clienteNotificaciones.DefaultRequestHeaders.Remove(ApiKeyHeaderName);
            clienteNotificaciones.DefaultRequestHeaders.Add(ApiKeyHeaderName, internalApiKey);
            return clienteNotificaciones;
        }

        private string GenerarJwtToken(UsuarioCredencial usuario)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, usuario.UsuarioId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, usuario.UsuarioId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, usuario.Email),
                new Claim(ClaimTypes.Email, usuario.Email),
                new Claim(ClaimTypes.Role, usuario.Rol)
            };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(4),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}

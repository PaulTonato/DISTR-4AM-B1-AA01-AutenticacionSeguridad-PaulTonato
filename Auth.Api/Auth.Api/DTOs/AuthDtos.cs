using System.ComponentModel.DataAnnotations;

namespace Auth.Api.DTOs
{
    public class RegistroDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(6)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "La confirmacion de contrasena es requerida.")]
        [Compare("Password", ErrorMessage = "La contrasena y su confirmacion no coinciden.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        public string Apellido { get; set; } = string.Empty;

        public string? Telefono { get; set; }
    }

    public class LoginDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class GoogleAuthDto
    {
        [Required]
        public string IdToken { get; set; } = string.Empty;
    }

    public class SolicitarRecuperacionDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;
    }

    public class RestablecerPasswordDto
    {
        [Required]
        public string Token { get; set; } = string.Empty;

        [Required, MinLength(6)]
        public string NewPassword { get; set; } = string.Empty;
    }

    public class CambiarPasswordDto
    {
        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required, MinLength(6)]
        public string NewPassword { get; set; } = string.Empty;
    }

    public class CrearPerfilDto
    {
        public Guid UsuarioId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Telefono { get; set; }
    }

    public class EnviarCorreoDto
    {
        public string Destinatario { get; set; } = string.Empty;
        public string Asunto { get; set; } = string.Empty;
        public string Contenido { get; set; } = string.Empty;
    }

    public class NotificacionRespuestaDto
    {
        public string? Mensaje { get; set; }
        public bool EnvioReal { get; set; }
    }
}

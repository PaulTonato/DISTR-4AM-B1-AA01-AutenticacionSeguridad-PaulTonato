using System.ComponentModel.DataAnnotations;

namespace Notificaciones.Api.DTOs
{
    public class EnviarCorreoDto
    {
        [Required, EmailAddress]
        public string Destinatario { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Asunto { get; set; } = string.Empty;

        [Required]
        public string Contenido { get; set; } = string.Empty;
    }

    public class HistorialNotificacionDto
    {
        public Guid NotificacionId { get; set; }
        public string Destinatario { get; set; } = string.Empty;
        public string Asunto { get; set; } = string.Empty;
        public string Contenido { get; set; } = string.Empty;
        public string EstadoEnvio { get; set; } = string.Empty;
        public DateTime FechaEnvio { get; set; }
    }
}

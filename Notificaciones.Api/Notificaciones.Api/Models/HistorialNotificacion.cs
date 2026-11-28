using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Notificaciones.Api.Models
{
    [Table("HistorialNotificaciones")]
    public class HistorialNotificacion
    {
        [Key]
        [Column("NotificacionId")]
        public Guid NotificacionId { get; set; } = Guid.NewGuid();

        [Required]
        [StringLength(150)]
        [Column("Destinatario")]
        public string Destinatario { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        [Column("Asunto")]
        public string Asunto { get; set; } = string.Empty;

        [Required]
        [Column("Contenido")]
        public string Contenido { get; set; } = string.Empty;

        [Required]
        [StringLength(250)]
        [Column("EstadoEnvio")]
        public string EstadoEnvio { get; set; } = "Enviado";

        [Column("FechaEnvio")]
        public DateTime FechaEnvio { get; set; } = DateTime.UtcNow;
    }
}

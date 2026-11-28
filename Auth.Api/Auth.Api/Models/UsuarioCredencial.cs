using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Auth.Api.Models
{
    [Table("UsuariosCredenciales")]
    public class UsuarioCredencial
    {
        [Key]
        [Column("UsuarioId")]
        public Guid UsuarioId { get; set; } = Guid.NewGuid();

        [Required]
        [StringLength(150)]
        [Column("Email")]
        public string Email { get; set; } = string.Empty;

        [Column("PasswordHash")]
        public string? PasswordHash { get; set; }

        [Required]
        [StringLength(20)]
        [Column("Rol")]
        public string Rol { get; set; } = "Cliente";

        [Column("EsCuentaActiva")]
        public bool EsCuentaActiva { get; set; } = true;

        [StringLength(255)]
        [Column("GoogleSubId")]
        public string? GoogleSubId { get; set; }

        [StringLength(255)]
        [Column("ResetPasswordToken")]
        public string? ResetPasswordToken { get; set; }

        [Column("ResetPasswordTokenExpiracion")]
        public DateTime? ResetPasswordTokenExpiracion { get; set; }

        [Column("AccessFailedCount")]
        public int AccessFailedCount { get; set; } = 0;

        [Column("LockoutEnd")]
        public DateTime? LockoutEnd { get; set; }

        [Column("FechaCreacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    }
}

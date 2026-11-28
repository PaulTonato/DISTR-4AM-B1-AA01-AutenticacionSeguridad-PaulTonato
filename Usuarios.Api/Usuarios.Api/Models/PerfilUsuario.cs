using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Usuarios.Api.Models
{
    [Table("PerfilesUsuarios")]
    public class PerfilUsuario
    {
        [Key]
        [Column("PerfilId")]
        public Guid PerfilId { get; set; } = Guid.NewGuid();

        [Required]
        [Column("UsuarioId")]
        public Guid UsuarioId { get; set; }

        [Required]
        [StringLength(100)]
        [Column("Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Column("Apellido")]
        public string Apellido { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        [Column("Email")]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        [Column("Telefono")]
        public string? Telefono { get; set; }

        [Column("FechaRegistro")]
        public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
    }
}

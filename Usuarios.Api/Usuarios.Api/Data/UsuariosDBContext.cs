using Microsoft.EntityFrameworkCore;
using Usuarios.Api.Models;

namespace Usuarios.Api.Data
{
    public class UsuariosDBContext : DbContext
    {
        public UsuariosDBContext(DbContextOptions<UsuariosDBContext> options) : base(options)
        {
        }

        public DbSet<PerfilUsuario> PerfilesUsuarios { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<PerfilUsuario>(entity =>
            {
                entity.HasKey(u => u.PerfilId);
                entity.HasIndex(u => u.UsuarioId).IsUnique();
                entity.HasIndex(u => u.Email);
            });
        }
    }
}

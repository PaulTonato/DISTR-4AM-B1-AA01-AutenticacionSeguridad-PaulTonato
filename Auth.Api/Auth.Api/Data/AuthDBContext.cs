using Auth.Api.Models;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace Auth.Api.Data
{
    public class AuthDBContext : DbContext
    {
        public AuthDBContext(DbContextOptions<AuthDBContext> options) : base(options)
        {
        }

        public DbSet<UsuarioCredencial> UsuariosCredenciales { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<UsuarioCredencial>(entity =>
            {
                entity.HasIndex(u => u.Email).IsUnique();
            });
        }
    }
}
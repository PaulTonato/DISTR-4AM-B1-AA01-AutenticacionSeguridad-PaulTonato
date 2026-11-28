using Microsoft.EntityFrameworkCore;
using Notificaciones.Api.Models;

namespace Notificaciones.Api.Data
{
    public class NotificacionesDBContext : DbContext
    {
        public NotificacionesDBContext(DbContextOptions<NotificacionesDBContext> options) : base(options)
        {
        }

        public DbSet<HistorialNotificacion> HistorialNotificaciones { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<HistorialNotificacion>(entity =>
            {
                entity.HasKey(n => n.NotificacionId);
                entity.Property(n => n.EstadoEnvio).HasMaxLength(250);
                entity.HasIndex(n => n.Destinatario);
                entity.HasIndex(n => n.FechaEnvio);
            });
        }
    }
}
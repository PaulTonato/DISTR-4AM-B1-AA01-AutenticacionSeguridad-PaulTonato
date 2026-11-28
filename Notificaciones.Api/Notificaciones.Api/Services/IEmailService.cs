namespace Notificaciones.Api.Services
{
    public interface IEmailService
    {
        Task<(bool exitoso, string? error)> EnviarCorreoAsync(string destinatario, string asunto, string contenido);
    }
}

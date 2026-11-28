using System.Text.RegularExpressions;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Notificaciones.Api.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<(bool exitoso, string? error)> EnviarCorreoAsync(string destinatario, string asunto, string contenido)
        {
            try
            {
                var host = _configuration["Smtp:Host"];
                var portStr = _configuration["Smtp:Port"];
                var user = _configuration["Smtp:User"];
                var pass = (_configuration["Smtp:Pass"] ?? string.Empty).Replace(" ", string.Empty);
                var configuredSender = _configuration["Smtp:SenderEmail"];
                var senderEmail = !string.IsNullOrWhiteSpace(configuredSender)
                    ? configuredSender
                    : (!string.IsNullOrWhiteSpace(user) ? user : "noreply@distribuida.com");
                var senderName = _configuration["Smtp:SenderName"];
                if (string.IsNullOrWhiteSpace(senderName))
                {
                    senderName = "Plataforma Comercial Distribuida";
                }
                var enableSsl = bool.Parse(_configuration["Smtp:EnableSsl"] ?? "true");

                if (string.IsNullOrWhiteSpace(host) ||
                    string.IsNullOrWhiteSpace(portStr) ||
                    string.IsNullOrWhiteSpace(user) ||
                    string.IsNullOrWhiteSpace(pass))
                {
                    _logger.LogError("Configuracion SMTP incompleta: configure Smtp:User y Smtp:Pass mediante User Secrets.");
                    return (false, "Configuracion SMTP incompleta. Configure Smtp:User y Smtp:Pass mediante User Secrets o variables de entorno.");
                }

                int port = int.Parse(portStr);

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(senderName, senderEmail));
                message.To.Add(new MailboxAddress(string.Empty, destinatario));
                message.Subject = asunto;

                var textoPlano = Regex.Replace(contenido, "<.*?>", " ").Trim();
                var bodyBuilder = new BodyBuilder
                {
                    HtmlBody = contenido,
                    TextBody = textoPlano
                };
                message.Body = bodyBuilder.ToMessageBody();

                using var client = new SmtpClient();
                var secureOption = enableSsl
                    ? (port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls)
                    : SecureSocketOptions.None;

                await client.ConnectAsync(host, port, secureOption);
                await client.AuthenticateAsync(user, pass);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("Correo real enviado exitosamente a {Destinatario}", destinatario);
                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al enviar correo SMTP a {Destinatario}: {Mensaje}", destinatario, ex.Message);
                return (false, ex.Message);
            }
        }
    }
}

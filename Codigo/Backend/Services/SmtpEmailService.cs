using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using SkyHelp.Models;
using SkyHelp.Services.Interfaces;

namespace SkyHelp.Services
{
    /// <summary>Configuración del correo (sección "Email" de appsettings / variables Email__*).</summary>
    public class EmailOptions
    {
        public const string SectionName = "Email";

        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public bool UseSsl { get; set; } = true;
        public string RemitenteCorreo { get; set; } = string.Empty;
        public string RemitenteNombre { get; set; } = "SkyHelp";
        public string? Usuario { get; set; }
        public string? Contrasena { get; set; }

        /// <summary>
        /// Clave de la API de Brevo (https://www.brevo.com). Si está definida, el correo se envía por
        /// HTTPS a la API de Brevo en lugar de SMTP. Necesario en plataformas que bloquean los puertos
        /// SMTP salientes (Render plan gratis bloquea 25, 465 y 587). El remitente
        /// (RemitenteCorreo) debe estar verificado en Brevo → Senders.
        /// </summary>
        public string? BrevoApiKey { get; set; }

        /// <summary>URL base del frontend para construir el enlace de restablecimiento.</summary>
        public string UrlBaseFrontend { get; set; } = string.Empty;
    }

    /// <summary>
    /// Envío de correos: por la API HTTPS de Brevo si hay <see cref="EmailOptions.BrevoApiKey"/>,
    /// si no por SMTP con <see cref="SmtpClient"/>.
    /// </summary>
    public class SmtpEmailService : IEmailService
    {
        public const string ClienteHttpBrevo = "Brevo";
        private const string UrlApiBrevo = "https://api.brevo.com/v3/smtp/email";

        private readonly EmailOptions _options;
        private readonly ILogger<SmtpEmailService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;

        public SmtpEmailService(IOptions<EmailOptions> options, ILogger<SmtpEmailService> logger,
            IHttpClientFactory httpClientFactory)
        {
            _options = options.Value;
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        public async Task EnviarCorreoRestablecimientoAsync(
            Usuarios usuario,
            string enlace,
            DateTime expiracion,
            CancellationToken cancellationToken = default)
        {
            var asunto = "SkyHelp - Restablecimiento de contraseña";

            // Cuerpo HTML. El enlace se inserta escapado y el token viaja en la URL.
            var nombre = WebUtility.HtmlEncode(usuario.NombreCompleto ?? usuario.NombreUsuarios ?? "usuario");
            var enlaceSeguro = WebUtility.HtmlEncode(enlace);
            var expiraLocal = expiracion.ToLocalTime().ToString("dd/MM/yyyy HH:mm");

            var cuerpo = $@"
<div style=""font-family: Arial, Helvetica, sans-serif; color:#222; max-width:520px; margin:0 auto;"">
  <h2 style=""color:#0d6efd;"">Restablece tu contraseña</h2>
  <p>Hola {nombre},</p>
  <p>Recibimos una solicitud para restablecer la contraseña de tu cuenta en <strong>SkyHelp</strong>.</p>
  <p style=""text-align:center; margin:28px 0;"">
    <a href=""{enlaceSeguro}""
       style=""background:#0d6efd; color:#fff; text-decoration:none; padding:12px 24px;
              border-radius:6px; display:inline-block; font-weight:bold;"">
      Restablecer contraseña
    </a>
  </p>
  <p>Este enlace caduca el <strong>{expiraLocal}</strong> y solo puede usarse una vez.</p>
  <p>Si no solicitaste este cambio, ignora este mensaje: tu contraseña actual seguirá siendo válida.</p>
  <hr style=""border:none; border-top:1px solid #eee; margin:24px 0;"" />
  <p style=""font-size:12px; color:#888;"">
    Si el botón no funciona, copia y pega esta dirección en tu navegador:<br />
    <span style=""word-break:break-all;"">{enlaceSeguro}</span>
  </p>
</div>";

            if (!string.IsNullOrWhiteSpace(_options.BrevoApiKey) && !string.IsNullOrWhiteSpace(_options.RemitenteCorreo))
            {
                await EnviarPorBrevoAsync(usuario.Correo, usuario.NombreCompleto, asunto, cuerpo, cancellationToken);
                _logger.LogInformation("Correo de restablecimiento enviado a {Correo} por Brevo.", usuario.Correo);
                return;
            }

            if (string.IsNullOrWhiteSpace(_options.Host) || string.IsNullOrWhiteSpace(_options.RemitenteCorreo))
            {
                // Modo desarrollo: sin SMTP configurado no se puede enviar el correo,
                // pero se registra el enlace para poder probar el flujo localmente.
                _logger.LogWarning(
                    "SMTP no configurado (Email:Host / Email:RemitenteCorreo). Enlace de restablecimiento para {Correo}: {Enlace}",
                    usuario.Correo, enlace);
                return;
            }

            using var mensaje = new MailMessage
            {
                From = new MailAddress(_options.RemitenteCorreo, _options.RemitenteNombre, System.Text.Encoding.UTF8),
                Subject = asunto,
                // Gmail cierra la conexion ("protocol violation") si el asunto/cuerpo
                // llevan caracteres no ASCII sin codificar correctamente.
                SubjectEncoding = System.Text.Encoding.UTF8,
                Body = cuerpo,
                BodyEncoding = System.Text.Encoding.UTF8,
                BodyTransferEncoding = System.Net.Mime.TransferEncoding.Base64,
                IsBodyHtml = true
            };
            mensaje.To.Add(usuario.Correo);

            // Codificar tambien el nombre del remitente para evitar no-ASCII en cabeceras.
            mensaje.Headers.Add("X-Mailer", "SkyHelp");

            using var cliente = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.UseSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Timeout = 30000
            };

            if (!string.IsNullOrWhiteSpace(_options.Usuario))
                cliente.Credentials = new NetworkCredential(_options.Usuario, _options.Contrasena);

            await cliente.SendMailAsync(mensaje, cancellationToken);
            _logger.LogInformation("Correo de restablecimiento enviado a {Correo} por SMTP.", usuario.Correo);
        }

        /// <summary>API transaccional de Brevo: POST /v3/smtp/email con la clave en la cabecera api-key.</summary>
        private async Task EnviarPorBrevoAsync(string destino, string? nombreDestino, string asunto, string html,
            CancellationToken cancellationToken)
        {
            var cliente = _httpClientFactory.CreateClient(ClienteHttpBrevo);
            using var peticion = new HttpRequestMessage(HttpMethod.Post, UrlApiBrevo)
            {
                Content = JsonContent.Create(new
                {
                    sender = new { name = _options.RemitenteNombre, email = _options.RemitenteCorreo },
                    to = new[] { new { email = destino, name = string.IsNullOrWhiteSpace(nombreDestino) ? destino : nombreDestino } },
                    subject = asunto,
                    htmlContent = html
                })
            };
            peticion.Headers.Add("api-key", _options.BrevoApiKey);
            peticion.Headers.Accept.ParseAdd("application/json");

            using var respuesta = await cliente.SendAsync(peticion, cancellationToken);
            if (!respuesta.IsSuccessStatusCode)
            {
                // El cuerpo de error de Brevo explica la causa (clave inválida, remitente sin verificar,
                // IP no autorizada...). No contiene la clave.
                var detalle = await respuesta.Content.ReadAsStringAsync(cancellationToken);
                if (detalle.Length > 500) detalle = detalle[..500];
                throw new InvalidOperationException(
                    $"Brevo rechazó el envío ({(int)respuesta.StatusCode} {respuesta.StatusCode}): {detalle}");
            }
        }
    }
}
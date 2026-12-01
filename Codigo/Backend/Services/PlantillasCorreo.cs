using System.Globalization;
using System.Net;

namespace SkyHelp.Services
{
    /// <summary>
    /// Plantillas de los correos de SkyHelp.
    ///
    /// El HTML está hecho para clientes de correo (Gmail, Outlook, Apple Mail): maquetado con
    /// tablas y estilos en línea, sin CSS externo ni JavaScript, ancho máximo de 560 px y fuentes
    /// del sistema. El logo se carga desde el frontend publicado (assets/img/logo-correo.jpg);
    /// si el cliente bloquea imágenes se ve el texto "SkyHelp" en su lugar.
    /// Colores: granate del logo (#7f1d1d) y rojo de la aplicación (#dc2626).
    /// </summary>
    public static class PlantillasCorreo
    {
        private const string Granate = "#7f1d1d";
        private const string Rojo = "#dc2626";
        private const string Texto = "#374151";
        private const string TextoSuave = "#6b7280";
        private const string Fondo = "#f3f4f6";
        private const string Borde = "#e5e7eb";
        private const string Fuente = "-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif";

        private static readonly CultureInfo Espanol = CultureInfo.GetCultureInfo("es-CO");

        public record Correo(string Asunto, string Html, string TextoPlano);

        public static Correo Restablecimiento(string? nombre, string enlace, DateTime expiracionUtc, string urlBaseFrontend)
        {
            var nombreVisible = string.IsNullOrWhiteSpace(nombre) ? "usuario" : nombre.Trim();
            var expira = expiracionUtc.ToLocalTime();
            var minutos = Math.Max(1, (int)Math.Round((expiracionUtc - DateTime.UtcNow).TotalMinutes));
            var vigencia = minutos >= 120 ? $"{minutos / 60} horas" : minutos >= 60 ? "1 hora" : $"{minutos} minutos";
            var fechaTexto = expira.ToString("dddd d 'de' MMMM 'a las' h:mm tt", Espanol);
            var baseUrl = (urlBaseFrontend ?? string.Empty).TrimEnd('/');
            var anio = DateTime.Now.Year;

            const string asunto = "Restablece tu contraseña de SkyHelp";

            string H(string s) => WebUtility.HtmlEncode(s);
            var logo = string.IsNullOrEmpty(baseUrl)
                ? $@"<span style=""font-family:Georgia,'Times New Roman',serif;font-size:28px;font-weight:bold;letter-spacing:2px;color:{Granate};"">SKYHELP</span>"
                : $@"<img src=""{H(baseUrl)}/assets/img/logo-correo.jpg"" width=""120"" height=""120"" alt=""SkyHelp""
                       style=""display:block;margin:0 auto;border:0;outline:none;width:120px;height:120px;font-family:Georgia,serif;font-size:24px;font-weight:bold;color:{Granate};"" />";

            var html = $@"<!DOCTYPE html>
<html lang=""es"" xmlns=""http://www.w3.org/1999/xhtml"">
<head>
<meta charset=""utf-8"" />
<meta name=""viewport"" content=""width=device-width, initial-scale=1"" />
<meta name=""color-scheme"" content=""light only"" />
<meta name=""supported-color-schemes"" content=""light"" />
<title>{H(asunto)}</title>
</head>
<body style=""margin:0;padding:0;background-color:{Fondo};-webkit-text-size-adjust:100%;"">
  <!-- Texto de vista previa (lo que se ve en la bandeja de entrada junto al asunto) -->
  <div style=""display:none;max-height:0;overflow:hidden;opacity:0;color:transparent;"">
    Usa este enlace para crear una nueva contraseña. Caduca en {H(vigencia)}.&#847;&zwnj;&nbsp;&#847;&zwnj;&nbsp;&#847;&zwnj;&nbsp;
  </div>
  <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""background-color:{Fondo};"">
    <tr>
      <td align=""center"" style=""padding:32px 16px;"">
        <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0""
               style=""max-width:560px;background-color:#ffffff;border-radius:12px;overflow:hidden;border:1px solid {Borde};"">
          <!-- Franja de color -->
          <tr><td style=""height:6px;line-height:6px;font-size:0;background-color:{Granate};background-image:linear-gradient(90deg,{Granate},{Rojo});"">&nbsp;</td></tr>
          <!-- Logo -->
          <tr><td align=""center"" style=""padding:32px 40px 8px 40px;"">{logo}</td></tr>
          <!-- Contenido -->
          <tr>
            <td style=""padding:16px 40px 8px 40px;font-family:{Fuente};color:{Texto};font-size:16px;line-height:1.6;"">
              <h1 style=""margin:0 0 20px 0;font-size:24px;line-height:1.3;color:#111827;font-weight:700;text-align:center;"">
                Restablece tu contraseña
              </h1>
              <p style=""margin:0 0 16px 0;"">Hola <strong>{H(nombreVisible)}</strong>,</p>
              <p style=""margin:0 0 24px 0;"">
                Recibimos una solicitud para restablecer la contraseña de tu cuenta en <strong>SkyHelp</strong>.
                Haz clic en el botón para crear una nueva:
              </p>
            </td>
          </tr>
          <!-- Botón -->
          <tr>
            <td align=""center"" style=""padding:0 40px 28px 40px;"">
              <table role=""presentation"" cellpadding=""0"" cellspacing=""0"" border=""0"">
                <tr>
                  <td align=""center"" bgcolor=""{Rojo}"" style=""border-radius:8px;background-color:{Rojo};"">
                    <a href=""{H(enlace)}"" target=""_blank""
                       style=""display:inline-block;padding:14px 36px;font-family:{Fuente};font-size:16px;font-weight:700;color:#ffffff;text-decoration:none;border-radius:8px;"">
                      Crear nueva contraseña
                    </a>
                  </td>
                </tr>
              </table>
            </td>
          </tr>
          <!-- Caducidad -->
          <tr>
            <td style=""padding:0 40px 24px 40px;"">
              <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0""
                     style=""background-color:#fef2f2;border-left:4px solid {Rojo};border-radius:6px;"">
                <tr>
                  <td style=""padding:14px 16px;font-family:{Fuente};font-size:14px;line-height:1.5;color:{Granate};"">
                    <strong>El enlace caduca en {H(vigencia)}</strong> ({H(fechaTexto)}) y solo se puede usar una vez.
                  </td>
                </tr>
              </table>
            </td>
          </tr>
          <tr>
            <td style=""padding:0 40px 28px 40px;font-family:{Fuente};font-size:14px;line-height:1.6;color:{TextoSuave};"">
              <p style=""margin:0 0 16px 0;"">
                <strong style=""color:{Texto};"">¿No fuiste tú?</strong> Ignora este correo: tu contraseña actual
                seguirá funcionando y nadie podrá cambiarla sin este enlace.
              </p>
              <p style=""margin:0;font-size:13px;"">
                Si el botón no funciona, copia y pega esta dirección en tu navegador:<br />
                <a href=""{H(enlace)}"" target=""_blank"" style=""color:{Rojo};word-break:break-all;"">{H(enlace)}</a>
              </p>
            </td>
          </tr>
          <!-- Pie -->
          <tr>
            <td style=""padding:20px 40px;background-color:#f9fafb;border-top:1px solid {Borde};font-family:{Fuente};font-size:12px;line-height:1.6;color:#9ca3af;text-align:center;"">
              <strong style=""color:{Granate};letter-spacing:1px;"">SKYHELP</strong><br />
              Sistema CRM de Gestión de Equipos<br />
              Este es un mensaje automático, por favor no lo respondas.<br />
              &copy; {anio} SkyHelp
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>";

            var texto = $@"Restablece tu contraseña de SkyHelp

Hola {nombreVisible},

Recibimos una solicitud para restablecer la contraseña de tu cuenta en SkyHelp.
Abre este enlace para crear una nueva:

{enlace}

El enlace caduca en {vigencia} ({fechaTexto}) y solo se puede usar una vez.

¿No fuiste tú? Ignora este correo: tu contraseña actual seguirá funcionando.

--
SkyHelp - Sistema CRM de Gestión de Equipos
Este es un mensaje automático, por favor no lo respondas.";

            return new Correo(asunto, html, texto);
        }
    }
}

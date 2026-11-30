using System.Net;
using RedAsp = Microsoft.AspNetCore.HttpOverrides.IPNetwork;

namespace SkyHelp.SeguridadRed
{
    /// <summary>
    /// IP real del cliente detrás de Cloudflare / proxies de la plataforma (Render, nginx, cloudflared).
    ///
    /// Las cabeceras de reenvío (<c>CF-Connecting-IP</c>, <c>X-Forwarded-For</c>) las puede escribir
    /// cualquiera, así que solo se leen cuando la conexión viene de un proxy de confianza:
    /// rangos publicados por Cloudflare (https://www.cloudflare.com/ips/), loopback y lo que se
    /// configure. Si alguien llama directo al servidor y las falsifica, se ignoran.
    ///
    /// Orden de resolución (cuando la conexión es de confianza):
    ///   1. <c>CF-Connecting-IP</c>: la escribe Cloudflare, una sola IP (la del visitante).
    ///   2. <c>X-Forwarded-For</c>: se recorre de derecha a izquierda saltando los proxies de
    ///      confianza; la primera IP que no lo es, es el visitante (lo que haya más a la izquierda
    ///      pudo escribirlo el propio cliente y no se usa).
    ///
    /// Configuración opcional (appsettings / variables de entorno):
    ///   "Seguridad:RangosCloudflare":    reemplaza la lista de abajo si Cloudflare la cambia.
    ///   "Seguridad:ProxiesDeConfianza":  rangos extra de proxies propios.
    ///   "Seguridad:ConfiarEnRedesPrivadas": true en plataformas como Render, donde la conexión
    ///                                    llega desde el proxy interno de la plataforma (IP
    ///                                    privada). Solo es seguro si el contenedor no es
    ///                                    accesible desde fuera.
    /// </summary>
    public static class IpCliente
    {
        public const int LongitudMaxima = 45; // IPv6 completa con IPv4 incrustada

        // Rangos oficiales de Cloudflare (https://www.cloudflare.com/ips-v4 y /ips-v6).
        public static readonly string[] RangosCloudflare =
        {
            "173.245.48.0/20", "103.21.244.0/22", "103.22.200.0/22", "103.31.4.0/22",
            "141.101.64.0/18", "108.162.192.0/18", "190.93.240.0/20", "188.114.96.0/20",
            "197.234.240.0/22", "198.41.128.0/17", "162.158.0.0/15", "104.16.0.0/13",
            "104.24.0.0/14", "172.64.0.0/13", "131.0.72.0/22",
            "2400:cb00::/32", "2606:4700::/32", "2803:f800::/32", "2405:b500::/32",
            "2405:8100::/32", "2a06:98c0::/29", "2c0f:f248::/32"
        };

        // Rangos privados donde viven los proxies internos de las plataformas (Render, etc.).
        private static readonly string[] RedesPrivadas =
        {
            "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "100.64.0.0/10", "fc00::/7"
        };

        // Loopback: solo un proceso del mismo equipo/contenedor puede conectarse desde aquí
        // (cloudflared, el proxy de la plataforma). Sin cabeceras de reenvío se registra tal cual.
        private static readonly string[] Loopback = { "127.0.0.0/8", "::1/128" };

        private static List<RedAsp> _confiables = new();
        private static int _diagnosticoEscrito;

        public static IServiceCollection AddIpRealCloudflare(this IServiceCollection services, IConfiguration config)
        {
            var rangos = config.GetSection("Seguridad:RangosCloudflare").Get<string[]>() is { Length: > 0 } propios
                ? propios : RangosCloudflare;
            var extra = (config.GetSection("Seguridad:ProxiesDeConfianza").Get<string[]>() ?? Array.Empty<string>())
                .Where(r => !string.IsNullOrWhiteSpace(r));
            if (config.GetValue<bool>("Seguridad:ConfiarEnRedesPrivadas"))
                extra = extra.Concat(RedesPrivadas);

            _confiables = rangos.Concat(Loopback).Concat(extra).Select(ParsearRango).ToList();
            return services;
        }

        /// <summary>
        /// Va lo primero del pipeline: reemplaza la IP de la conexión por la del visitante para
        /// que logs, auditoría y límites de solicitudes ya vean la IP real.
        /// </summary>
        public static IApplicationBuilder UseIpRealCloudflare(this IApplicationBuilder app)
        {
            return app.Use(async (contexto, siguiente) =>
            {
                Resolver(contexto);
                await siguiente();
            });
        }

        private static void Resolver(HttpContext contexto)
        {
            var conexion = Normalizar(contexto.Connection.RemoteIpAddress);
            if (conexion == null || !EsConfiable(conexion)) return;

            var visitante = LeerIp(contexto.Request.Headers["CF-Connecting-IP"].ToString())
                            ?? DesdeXForwardedFor(contexto.Request.Headers["X-Forwarded-For"].ToString());
            if (visitante != null)
                contexto.Connection.RemoteIpAddress = visitante;

            var proto = contexto.Request.Headers["X-Forwarded-Proto"].ToString().Split(',').LastOrDefault()?.Trim();
            if (proto is "http" or "https")
                contexto.Request.Scheme = proto;

            // Si aun así queda una IP interna y llegaron cabeceras de reenvío, se deja UNA advertencia
            // en Logs con ellas, para poder ajustar la configuración del proxy de la plataforma.
            var final = Normalizar(contexto.Connection.RemoteIpAddress);
            if (final != null && EsConfiable(final) && contexto.Request.Path.StartsWithSegments("/api"))
            {
                var cabeceras = string.Join("; ", contexto.Request.Headers
                    .Where(h => h.Key.Contains("forward", StringComparison.OrdinalIgnoreCase)
                             || h.Key.StartsWith("cf-", StringComparison.OrdinalIgnoreCase)
                             || h.Key.Contains("real-ip", StringComparison.OrdinalIgnoreCase)
                             || h.Key.Contains("client-ip", StringComparison.OrdinalIgnoreCase))
                    .Select(h => $"{h.Key}={h.Value}"));
                if (cabeceras.Length > 0 && Interlocked.Exchange(ref _diagnosticoEscrito, 1) == 0)
                    contexto.RequestServices.GetService<ILoggerFactory>()?
                        .CreateLogger("SkyHelp.Seguridad.IpCliente")
                        .LogWarning("No se pudo obtener la IP pública del visitante: la conexión llega desde {Conexion} y las cabeceras de reenvío son: {Cabeceras}",
                            conexion, cabeceras);
            }
        }

        /// <summary>Recorre X-Forwarded-For de derecha a izquierda saltando proxies de confianza.</summary>
        private static IPAddress? DesdeXForwardedFor(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return null;
            IPAddress? ultimaValida = null;
            foreach (var parte in valor.Split(',').Reverse())
            {
                var ip = LeerIp(parte);
                if (ip == null) break; // valor corrupto: no se sigue confiando en lo que hay a la izquierda
                ultimaValida = ip;
                if (!EsConfiable(ip)) return ip;
            }
            return ultimaValida;
        }

        private static IPAddress? LeerIp(string? texto)
        {
            texto = texto?.Trim();
            if (string.IsNullOrEmpty(texto) || texto.Contains(',')) return null;
            // "1.2.3.4:5678" o "[2001:db8::1]:5678"
            if (texto.StartsWith('[') && texto.IndexOf(']') is var cierre and > 0) texto = texto[1..cierre];
            else if (texto.Count(c => c == ':') == 1) texto = texto[..texto.IndexOf(':')];
            return IPAddress.TryParse(texto, out var ip) ? Normalizar(ip) : null;
        }

        private static IPAddress? Normalizar(IPAddress? ip) =>
            ip != null && ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip;

        private static bool EsConfiable(IPAddress ip) => _confiables.Any(r => r.Contains(ip));

        /// <summary>IP del cliente ya resuelta por UseIpRealCloudflare (null fuera de una petición).</summary>
        public static string? Obtener(HttpContext? contexto)
        {
            var ip = Normalizar(contexto?.Connection.RemoteIpAddress);
            if (ip == null) return null;
            var texto = ip.ToString();
            return texto.Length <= LongitudMaxima ? texto : texto[..LongitudMaxima];
        }

        private static RedAsp ParsearRango(string cidr)
        {
            var partes = cidr.Trim().Split('/');
            if (partes.Length != 2 || !IPAddress.TryParse(partes[0], out var red) || !int.TryParse(partes[1], out var prefijo))
                throw new InvalidOperationException($"Rango de IP inválido en la configuración de seguridad: '{cidr}'.");
            return new RedAsp(red, prefijo);
        }
    }
}

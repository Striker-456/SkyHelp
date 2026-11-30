using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using RedAsp = Microsoft.AspNetCore.HttpOverrides.IPNetwork;

namespace SkyHelp.SeguridadRed
{
    /// <summary>
    /// IP real del cliente detrás de Cloudflare.
    ///
    /// Cloudflare se conecta al servidor desde sus propias IPs y manda la del visitante en la
    /// cabecera <c>CF-Connecting-IP</c>. Esa cabecera la puede escribir cualquiera, así que solo
    /// se acepta cuando la conexión viene de un rango publicado por Cloudflare
    /// (https://www.cloudflare.com/ips/). Si alguien llama directo al servidor y la falsifica,
    /// se ignora y se usa la IP de la conexión.
    ///
    /// Configuración opcional (appsettings / variables de entorno):
    ///   "Seguridad:RangosCloudflare":    reemplaza la lista de abajo si Cloudflare la cambia.
    ///   "Seguridad:ProxiesDeConfianza":  rangos extra, p. ej. "127.0.0.1/32" si se usa
    ///                                    Cloudflare Tunnel (cloudflared corre en el mismo equipo).
    ///   "Seguridad:ConfiarEnRedesPrivadas": true en plataformas como Render, donde Cloudflare
    ///                                    está delante pero la conexión llega desde el proxy
    ///                                    interno de la plataforma (IP privada). Solo es seguro
    ///                                    si el contenedor no es accesible desde fuera.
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

        public static IServiceCollection AddIpRealCloudflare(this IServiceCollection services, IConfiguration config)
        {
            var rangos = config.GetSection("Seguridad:RangosCloudflare").Get<string[]>() is { Length: > 0 } propios
                ? propios : RangosCloudflare;
            var extra = (config.GetSection("Seguridad:ProxiesDeConfianza").Get<string[]>() ?? Array.Empty<string>())
                .Where(r => !string.IsNullOrWhiteSpace(r));
            if (config.GetValue<bool>("Seguridad:ConfiarEnRedesPrivadas"))
                extra = extra.Concat(RedesPrivadas);

            services.Configure<ForwardedHeadersOptions>(o =>
            {
                o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                o.ForwardedForHeaderName = "CF-Connecting-IP"; // una sola IP: la del visitante
                o.ForwardLimit = 1;
                o.RequireHeaderSymmetry = false;
                // Por defecto ASP.NET confía en localhost; aquí solo se confía en Cloudflare
                // (y en lo que se configure explícitamente).
                o.KnownNetworks.Clear();
                o.KnownProxies.Clear();
                foreach (var cidr in rangos.Concat(extra))
                    o.KnownNetworks.Add(ParsearRango(cidr));
            });
            return services;
        }

        /// <summary>IP del cliente ya resuelta por UseForwardedHeaders (null fuera de una petición).</summary>
        public static string? Obtener(HttpContext? contexto)
        {
            var ip = contexto?.Connection.RemoteIpAddress;
            if (ip == null) return null;
            if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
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

using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace SkyHelp.SeguridadRed
{
    /// <summary>
    /// Límite de solicitudes (HTTP 429 Too Many Requests).
    ///
    ///  - Global, para toda la API: por usuario si hay sesión, por IP real si no.
    ///  - "auth": login, registro y restablecer contraseña, por IP (frena fuerza bruta).
    ///  - "recuperacion": pedir el correo de recuperación, por IP (evita usar el servidor
    ///    para mandar correos masivos a terceros).
    ///
    /// Valores por defecto ajustables en "LimiteSolicitudes" (appsettings).
    /// Al rechazar se responde 429 con la cabecera Retry-After y un JSON en español.
    /// </summary>
    public static class LimitesSolicitudes
    {
        public const string PoliticaAuth = "auth";
        public const string PoliticaRecuperacion = "recuperacion";

        public static IServiceCollection AddLimitesSolicitudes(this IServiceCollection services, IConfiguration config)
        {
            var s = config.GetSection("LimiteSolicitudes");
            int porMinutoUsuario = s.GetValue("PorMinutoUsuario", 300);
            int porMinutoAnonimo = s.GetValue("PorMinutoAnonimo", 60);
            int authPorMinuto = s.GetValue("AuthPorMinuto", 10);
            int recuperacionCada15Min = s.GetValue("RecuperacionCada15Minutos", 5);

            services.AddRateLimiter(o =>
            {
                o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // Global: solo /api (los archivos del frontend no cuentan).
                o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                {
                    if (!ctx.Request.Path.StartsWithSegments("/api"))
                        return RateLimitPartition.GetNoLimiter("estaticos");

                    var idUsuario = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
                    return idUsuario != null
                        ? RateLimitPartition.GetFixedWindowLimiter("u:" + idUsuario, _ => Ventana(porMinutoUsuario, TimeSpan.FromMinutes(1)))
                        : RateLimitPartition.GetFixedWindowLimiter("ip:" + Clave(ctx), _ => Ventana(porMinutoAnonimo, TimeSpan.FromMinutes(1)));
                });

                o.AddPolicy(PoliticaAuth, ctx => RateLimitPartition.GetFixedWindowLimiter(
                    "auth:" + Clave(ctx), _ => Ventana(authPorMinuto, TimeSpan.FromMinutes(1))));

                o.AddPolicy(PoliticaRecuperacion, ctx => RateLimitPartition.GetFixedWindowLimiter(
                    "rec:" + Clave(ctx), _ => Ventana(recuperacionCada15Min, TimeSpan.FromMinutes(15))));

                o.OnRejected = async (contexto, ct) =>
                {
                    var http = contexto.HttpContext;
                    int segundos = contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera)
                        ? (int)Math.Ceiling(espera.TotalSeconds) : 60;
                    http.Response.Headers.RetryAfter = segundos.ToString();

                    http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SkyHelp.Seguridad")
                        .LogWarning("Límite de solicitudes excedido por {UsuarioIntento} en {Ruta} (IP {Ip}). Debe esperar {Segundos} s.",
                            SkyHelp.Logging.ContextoLog.Usuario(http) ?? "anónimo", http.Request.Path.Value,
                            IpCliente.Obtener(http) ?? "desconocida", segundos);

                    await http.Response.WriteAsJsonAsync(new
                    {
                        mensaje = $"Demasiadas solicitudes. Espera {(segundos >= 120 ? $"{(int)Math.Ceiling(segundos / 60.0)} minutos" : $"{segundos} segundos")} e inténtalo de nuevo.",
                        reintentarEnSegundos = segundos
                    }, ct);
                };
            });
            return services;
        }

        private static string Clave(HttpContext ctx) => IpCliente.Obtener(ctx) ?? "sin-ip";

        // Ventana fija: informa el tiempo exacto que falta para el siguiente cupo (Retry-After).
        // Sin cola: lo que excede se rechaza de inmediato.
        private static FixedWindowRateLimiterOptions Ventana(int permitidas, TimeSpan ventana) => new()
        {
            PermitLimit = permitidas,
            Window = ventana,
            QueueLimit = 0
        };
    }
}

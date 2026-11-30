using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using SkyHelp.Context;
using SkyHelp.Models;

namespace SkyHelp.Logging
{
    /// <summary>
    /// Datos que una petición puede dejar para los logs cuando todavía no hay sesión.
    /// Ej.: en el login se guarda el correo con el que se intentó entrar, para que los logs
    /// de esa petición (incluido un intento fallido) muestren quién fue.
    /// </summary>
    public static class ContextoLog
    {
        private const string ClaveUsuario = "SkyHelp.UsuarioIntento";

        public static void IndicarUsuario(HttpContext contexto, string? correo)
        {
            if (!string.IsNullOrWhiteSpace(correo))
                contexto.Items[ClaveUsuario] = correo.Trim();
        }

        public static string? UsuarioIndicado(HttpContext? contexto) =>
            contexto?.Items.TryGetValue(ClaveUsuario, out var valor) == true ? valor as string : null;

        /// <summary>Usuario de la petición: el de la sesión o, si no hay, el correo indicado.</summary>
        public static string? Usuario(HttpContext? contexto) =>
            contexto?.User.Identity?.IsAuthenticated == true ? contexto.User.Identity.Name : UsuarioIndicado(contexto);
    }

    /// <summary>
    /// En las rutas públicas que reciben un correo (login, recuperación, registro) lee el campo
    /// "correo" del cuerpo ANTES del límite de solicitudes. Así, si la petición se rechaza con
    /// 429 (y nunca llega al controlador), los logs igual muestran quién lo intentó.
    /// Solo se lee el correo; el resto del cuerpo (p. ej. la contraseña) no se guarda.
    /// </summary>
    public sealed class IdentificarIntentoMiddleware
    {
        private static readonly PathString[] Rutas =
        {
            "/api/Auth/login", "/api/Auth/SolicitarRestablecimiento", "/api/Usuarios/CrearUsuario"
        };
        private const int TamanoMaximo = 16 * 1024;

        private readonly RequestDelegate _siguiente;

        public IdentificarIntentoMiddleware(RequestDelegate siguiente) => _siguiente = siguiente;

        public async Task InvokeAsync(HttpContext contexto)
        {
            var peticion = contexto.Request;
            if (HttpMethods.IsPost(peticion.Method)
                && Rutas.Any(r => peticion.Path.Equals(r, StringComparison.OrdinalIgnoreCase))
                && peticion.ContentLength is > 0 and <= TamanoMaximo
                && peticion.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true)
            {
                // Permite volver a leer el cuerpo: el controlador lo necesita después.
                peticion.EnableBuffering();
                try
                {
                    using var json = await JsonDocument.ParseAsync(peticion.Body, cancellationToken: contexto.RequestAborted);
                    if (json.RootElement.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var campo in json.RootElement.EnumerateObject())
                        {
                            if (string.Equals(campo.Name, "correo", StringComparison.OrdinalIgnoreCase)
                                && campo.Value.ValueKind == JsonValueKind.String)
                            {
                                ContextoLog.IndicarUsuario(contexto, campo.Value.GetString());
                                break;
                            }
                        }
                    }
                }
                catch (JsonException) { /* cuerpo inválido: el controlador responderá el error */ }
                finally
                {
                    peticion.Body.Position = 0;
                }
            }

            await _siguiente(contexto);
        }
    }

    /// <summary>Cola en memoria entre los loggers (que no deben bloquear) y el escritor en segundo plano.</summary>
    public sealed class ColaLogs
    {
        public Channel<LogSistema> Canal { get; } = Channel.CreateBounded<LogSistema>(new BoundedChannelOptions(10_000)
        {
            // Si la base no responde y la cola se llena, se descartan los más viejos en lugar de frenar la API.
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true
        });
    }

    /// <summary>
    /// Proveedor de logging que guarda en la tabla Logs:
    ///  - todo lo de SkyHelp desde nivel Información,
    ///  - lo del framework solo desde Advertencia,
    ///  - nada de Entity Framework (sus comandos SQL inundarían la tabla y el propio guardado de logs
    ///    generaría más logs).
    /// </summary>
    public sealed class BaseDatosLoggerProvider : ILoggerProvider
    {
        private readonly ColaLogs _cola;
        private readonly IHttpContextAccessor _accesor;

        public BaseDatosLoggerProvider(ColaLogs cola, IHttpContextAccessor accesor)
        {
            _cola = cola;
            _accesor = accesor;
        }

        public ILogger CreateLogger(string categoria) => new BaseDatosLogger(categoria, _cola, _accesor);

        public void Dispose() { }
    }

    internal sealed class BaseDatosLogger : ILogger
    {
        // Los enlaces de restablecimiento llevan un token secreto: nunca debe quedar en los logs.
        private static readonly Regex PatronToken = new(@"(token=)[A-Za-z0-9_\-%]+", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly string _categoria;
        private readonly ColaLogs _cola;
        private readonly IHttpContextAccessor _accesor;
        private readonly LogLevel _nivelMinimo;

        public BaseDatosLogger(string categoria, ColaLogs cola, IHttpContextAccessor accesor)
        {
            _categoria = categoria;
            _cola = cola;
            _accesor = accesor;
            _nivelMinimo =
                categoria.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) ? LogLevel.None :
                categoria.StartsWith("SkyHelp", StringComparison.Ordinal) ? LogLevel.Information :
                LogLevel.Warning;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) =>
            logLevel != LogLevel.None && _nivelMinimo != LogLevel.None && logLevel >= _nivelMinimo;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;

            var registro = new LogSistema
            {
                Fecha = DateTime.Now,
                Nivel = NombreNivel(logLevel),
                Origen = Recortar(_categoria, 200)!,
                Mensaje = Recortar(Ocultar(formatter(state, exception)), 4000) ?? string.Empty,
                Excepcion = Recortar(Ocultar(exception?.ToString()), 8000)
            };

            // Datos estructurados que envía el middleware de peticiones.
            if (state is IEnumerable<KeyValuePair<string, object?>> valores)
            {
                foreach (var (clave, valor) in valores)
                {
                    switch (clave)
                    {
                        case "Metodo": registro.Metodo = Recortar(valor?.ToString(), 10); break;
                        case "Ruta": registro.Ruta = Recortar(Ocultar(valor?.ToString()), 300); break;
                        case "CodigoEstado" when valor is int c: registro.CodigoEstado = c; break;
                        case "DuracionMs" when valor is long d: registro.DuracionMs = (int)Math.Min(d, int.MaxValue); break;
                    }
                }
            }

            var http = _accesor.HttpContext;
            var usuario = http?.User;
            registro.Usuario = Recortar(ContextoLog.Usuario(http), 100);
            registro.DireccionIp = SkyHelp.SeguridadRed.IpCliente.Obtener(http);

            _cola.Canal.Writer.TryWrite(registro);
        }

        private static string NombreNivel(LogLevel nivel) => nivel switch
        {
            LogLevel.Critical => "Crítico",
            LogLevel.Error => "Error",
            LogLevel.Warning => "Advertencia",
            LogLevel.Information => "Información",
            _ => "Depuración"
        };

        private static string? Ocultar(string? texto) =>
            texto == null ? null : PatronToken.Replace(texto, "$1[oculto]");

        private static string? Recortar(string? texto, int maximo) =>
            texto == null ? null : (texto.Length <= maximo ? texto : texto[..maximo]);
    }

    /// <summary>
    /// Guarda en la base, por lotes, lo que llega a la cola. Además borra los logs de más de
    /// 30 días una vez al día. Sus propios errores van a la consola (no al logger) para no
    /// entrar en un ciclo si la base de datos no está disponible.
    /// </summary>
    public sealed class EscritorLogsService : BackgroundService
    {
        private static readonly TimeSpan Retencion = TimeSpan.FromDays(30);

        private readonly ColaLogs _cola;
        private readonly IServiceScopeFactory _scopes;
        private DateTime _ultimaLimpieza = DateTime.MinValue;

        public EscritorLogsService(ColaLogs cola, IServiceScopeFactory scopes)
        {
            _cola = cola;
            _scopes = scopes;
        }

        protected override async Task ExecuteAsync(CancellationToken detener)
        {
            var lector = _cola.Canal.Reader;
            var lote = new List<LogSistema>(200);

            while (!detener.IsCancellationRequested)
            {
                try
                {
                    if (!await lector.WaitToReadAsync(detener)) break;

                    // Juntar lo que haya llegado (máx. 200) para guardarlo en una sola operación.
                    var reloj = Stopwatch.StartNew();
                    while (lote.Count < 200 && reloj.ElapsedMilliseconds < 500)
                    {
                        if (lector.TryRead(out var registro)) lote.Add(registro);
                        else await Task.Delay(50, detener);
                    }

                    await GuardarAsync(lote, detener);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[Logs] No se pudieron guardar {lote.Count} registro(s): {ex.Message}");
                }
                finally
                {
                    lote.Clear();
                }
            }

            // Al apagar el servidor, guardar lo que quede en la cola.
            while (lector.TryRead(out var pendiente)) lote.Add(pendiente);
            if (lote.Count > 0)
            {
                try { await GuardarAsync(lote, CancellationToken.None); }
                catch (Exception ex) { Console.Error.WriteLine($"[Logs] Error al guardar al apagar: {ex.Message}"); }
            }
        }

        private async Task GuardarAsync(List<LogSistema> lote, CancellationToken ct)
        {
            using var scope = _scopes.CreateScope();
            var contexto = scope.ServiceProvider.GetRequiredService<SkyHelpContext>();

            if (lote.Count > 0)
            {
                contexto.Logs.AddRange(lote);
                await contexto.SaveChangesAsync(ct);
            }

            if (DateTime.Now - _ultimaLimpieza > TimeSpan.FromDays(1))
            {
                var limite = DateTime.Now - Retencion;
                await contexto.Logs.Where(l => l.Fecha < limite).ExecuteDeleteAsync(ct);
                _ultimaLimpieza = DateTime.Now;
            }
        }
    }

    /// <summary>
    /// Registra cada petición a la API: método, ruta, código de respuesta, duración y usuario.
    /// Nivel según el resultado: 5xx = Error, 4xx = Advertencia, resto = Información.
    /// La consulta de la propia pantalla de Logs no se registra (si no, mirar los logs los llenaría).
    /// </summary>
    public sealed class RegistroPeticionesMiddleware
    {
        private readonly RequestDelegate _siguiente;
        private readonly ILogger _logger;

        public RegistroPeticionesMiddleware(RequestDelegate siguiente, ILoggerFactory fabrica)
        {
            _siguiente = siguiente;
            _logger = fabrica.CreateLogger("SkyHelp.Peticiones");
        }

        public async Task InvokeAsync(HttpContext contexto)
        {
            var ruta = contexto.Request.Path;
            if (!ruta.StartsWithSegments("/api") || ruta.StartsWithSegments("/api/Logs", StringComparison.OrdinalIgnoreCase)
                || HttpMethods.IsOptions(contexto.Request.Method))
            {
                await _siguiente(contexto);
                return;
            }

            var reloj = Stopwatch.StartNew();
            Exception? error = null;
            try
            {
                await _siguiente(contexto);
            }
            catch (Exception ex)
            {
                error = ex;
                throw;
            }
            finally
            {
                reloj.Stop();
                var codigo = error != null ? StatusCodes.Status500InternalServerError : contexto.Response.StatusCode;
                var nivel = codigo >= 500 ? LogLevel.Error : codigo >= 400 ? LogLevel.Warning : LogLevel.Information;
                _logger.Log(nivel, error,
                    "{Metodo} {Ruta} respondió {CodigoEstado} en {DuracionMs} ms",
                    contexto.Request.Method, ruta.Value, codigo, reloj.ElapsedMilliseconds);
            }
        }
    }
}

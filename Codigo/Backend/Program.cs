using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using SkyHelp.Context;
using SkyHelp.SeguridadRed;
using Microsoft.OpenApi.Models;
using System.Security.Cryptography.Xml;
using System.Text;

// PostgreSQL: conservar la semántica de fechas de SQL Server (ver SkyHelpContext).
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// Render (y otras plataformas) indican en la variable PORT el puerto en el que deben escuchar.
var puertoPlataforma = Environment.GetEnvironmentVariable("PORT");
if (int.TryParse(puertoPlataforma, out var puerto))
    builder.WebHost.UseUrls($"http://+:{puerto}");

// Make configuration resilient when launching from bin/Debug (working dir may differ)
builder.Configuration
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);
// Volver a agregar los user-secrets después de los JSON: si no, los valores de ejemplo de
// appsettings.Development.json (p. ej. Email:Host vacío) pisan los secretos configurados.
if (builder.Environment.IsDevelopment())
    builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddExternal(builder.Configuration);

// Logs del sistema en la base de datos (apartado "Logs" del administrador).
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<SkyHelp.Logging.ColaLogs>();
builder.Services.AddSingleton<ILoggerProvider, SkyHelp.Logging.BaseDatosLoggerProvider>();
builder.Services.AddHostedService<SkyHelp.Logging.EscritorLogsService>();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo { Title = "MicroserviceCRUD", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = @"JWT Authorization header using the Bearer scheme <br /> <br />
                        Enter Bearer [space] and then your token in the text input bellow <br /> <br />
                        Example: 'Bearer 123456abcdefg' <br /> <br />.",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement()
    {
        {
            new OpenApiSecurityScheme()
            {
                Reference = new OpenApiReference()
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                },
                Scheme = "oauth2",
                Name = "Bearer",
                In = ParameterLocation.Header,
            },
            new List<string>()
        }
    });
});
// Orígenes que pueden llamar a la API desde otro dominio, p. ej. el frontend en Vercel
// ("Cors:OrigenesPermitidos", variable Cors__OrigenesPermitidos__0 = https://skyhelp.vercel.app).
// Además se permiten localhost (desarrollo) y *.devtunnels.ms (túneles de desarrollo).
var origenesPermitidos = (builder.Configuration.GetSection("Cors:OrigenesPermitidos").Get<string[]>() ?? Array.Empty<string>())
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .Select(o => o.Trim().TrimEnd('/'))
    .ToHashSet(StringComparer.OrdinalIgnoreCase);
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigin",
        corsBuilder => corsBuilder
            .SetIsOriginAllowed(origin =>
            {
                if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri)) return false;
                return origenesPermitidos.Contains(origin.TrimEnd('/'))
                    || uri.IsLoopback
                    || uri.Host.EndsWith(".devtunnels.ms", StringComparison.OrdinalIgnoreCase);
            })
            .AllowAnyMethod()
            .AllowAnyHeader()
            // Desde otro dominio el navegador solo deja leer estas cabeceras si se exponen:
            // nombre del archivo de los reportes y tiempo de espera del 429.
            .WithExposedHeaders("Content-Disposition", "Retry-After"));
});

// IP real del cliente (detrás de Cloudflare) y límites de solicitudes (429). Ver carpeta Seguridad.
builder.Services.AddIpRealCloudflare(builder.Configuration);
builder.Services.AddLimitesSolicitudes(builder.Configuration);

var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrWhiteSpace(jwtKey))
    throw new InvalidOperationException("Falta la configuración 'Jwt:Key'. Revisa appsettings.json o variables de entorno.");
if (string.IsNullOrWhiteSpace(jwtIssuer))
    throw new InvalidOperationException("Falta la configuración 'Jwt:Issuer'. Revisa appsettings.json o variables de entorno.");
if (string.IsNullOrWhiteSpace(jwtAudience))
    throw new InvalidOperationException("Falta la configuración 'Jwt:Audience'. Revisa appsettings.json o variables de entorno.");

var key = Encoding.ASCII.GetBytes(jwtKey);
builder.Services.AddAuthentication(x =>
{
    x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(x =>
{
    x.RequireHttpsMetadata = false;
    x.SaveToken = true;
    x.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(key)
    };
    // Un usuario eliminado (borrado lógico), desactivado o inexistente pierde el acceso de
    // inmediato, aunque todavía tenga un token sin expirar.
    x.Events = new JwtBearerEvents
    {
        OnTokenValidated = async ctx =>
        {
            var idStr = ctx.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(idStr, out var idUsuario))
            {
                ctx.Fail("Token sin identificador de usuario.");
                return;
            }

            var db = ctx.HttpContext.RequestServices.GetRequiredService<SkyHelpContext>();
            var cuenta = await db.Usuarios.AsNoTracking()
                .Where(u => u.IdUsuario == idUsuario)
                .Select(u => new { u.FechaEliminacion, u.EstadoCuenta, NombreRol = u.Rol != null ? u.Rol.NombreRol : null })
                .FirstOrDefaultAsync();
            if (cuenta == null)
                ctx.Fail("La cuenta no existe.");
            else if (cuenta.FechaEliminacion != null)
                ctx.Fail("La cuenta fue eliminada.");
            else if (!string.Equals(cuenta.EstadoCuenta?.Trim(), "Activo", StringComparison.OrdinalIgnoreCase))
                ctx.Fail("La cuenta está inactiva.");
            // Si el admin le cambió el rol, el token viejo (con el rol anterior) deja de servir:
            // así un administrador degradado no conserva permisos hasta que el token expire.
            else if (!ctx.Principal!.IsInRole(SkyHelp.Authorization.RoleClaimMapper.ToJwtRole(cuenta.NombreRol)))
                ctx.Fail("El rol de la cuenta cambió. Inicia sesión de nuevo.");
        }
    };
});

var app = builder.Build();

// Aplica las migraciones pendientes al arrancar. En Docker, el PostgreSQL recién creado no
// tiene tablas hasta que algo las crea, y no hay un paso aparte que corra
// `dotnet ef database update`. Migrate() no hace nada si la base ya está al día.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SkyHelp.Context.SkyHelpContext>();
    db.Database.Migrate();
    // En Supabase: cierra el acceso a las tablas por su API REST pública (ver ProteccionSupabase).
    ProteccionSupabase.Aplicar(db);
}

// Primero de todo: reemplaza la IP de la conexión por la del visitante (CF-Connecting-IP o
// X-Forwarded-For, ver Seguridad/IpCliente)
// solo si la petición llegó desde un proxy de confianza. Todo lo que sigue (logs, auditoría, límites) ya
// ve la IP real.
app.UseIpRealCloudflare();

// Cabeceras de seguridad básicas para la API y el frontend servido desde aquí.
app.Use(async (context, next) =>
{
    var h = context.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});

// Red de seguridad: cualquier excepción no controlada por un try/catch local
// (o que se les escape) termina aquí en vez de tumbar la respuesta sin registro.
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var feature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        if (feature?.Error is Exception ex)
        {
            var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "Excepción no controlada en {Path}", context.Request.Path);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(new
        {
            mensaje = "Ocurrió un error interno. Intenta de nuevo más tarde."
        }));
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// En Docker el HTTPS lo terminan nginx/Cloudflare; el contenedor solo habla HTTP interno.
if (!app.Configuration.GetValue<bool>("DOTNET_RUNNING_IN_CONTAINER"))
    app.UseHttpsRedirection();

app.UseCors("AllowSpecificOrigin");

// Antes del limitador: así también quedan registradas las peticiones rechazadas (429).
app.UseMiddleware<SkyHelp.Logging.RegistroPeticionesMiddleware>();
// Antes del limitador: identifica el correo de login/recuperación/registro aunque se rechace con 429.
app.UseMiddleware<SkyHelp.Logging.IdentificarIntentoMiddleware>();

app.UseAuthentication();
// Después de autenticar: el límite global se cuenta por usuario cuando hay sesión.
app.UseRateLimiter();
app.Use(async (context, next) =>
{
    await next();

    // Si el endpoint ya escribió su propio mensaje (p. ej. Unauthorized("Credenciales inválidas.")),
    // la respuesta ya comenzó y no se puede tocar: solo se rellena el cuerpo de los 401/403 vacíos.
    if (context.Response.HasStarted)
        return;

    if (context.Response.StatusCode == StatusCodes.Status401Unauthorized)
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(new
        {
            mensaje = "No autenticado. Debe iniciar sesión para acceder a este recurso."
        }));
    }
    else if (context.Response.StatusCode == StatusCodes.Status403Forbidden)
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(new
        {
            mensaje = "Acceso denegado. No tiene permisos suficientes para realizar esta acción."
        }));
    }
});
app.UseAuthorization();

app.MapControllers();

// Comprobación de salud (Docker, balanceadores): 200 si la API responde y llega a la base.
// Fuera de /api: no cuenta para el límite de solicitudes ni llena la tabla de Logs.
app.MapGet("/salud", async (SkyHelpContext db, CancellationToken ct) =>
        await db.Database.CanConnectAsync(ct)
            ? Results.Ok(new { estado = "ok" })
            : Results.Json(new { estado = "sin base de datos" }, statusCode: StatusCodes.Status503ServiceUnavailable))
   .AllowAnonymous();

// Servir el frontend DESPUÉS de los controladores API
var frontendPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Frontend"));
if (Directory.Exists(frontendPath))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(frontendPath),
        RequestPath = "",
        // Sin esto el navegador reutiliza JS/CSS viejos tras una actualización. "no-cache" no
        // impide guardarlos: obliga a preguntar si cambiaron (si no, el servidor responde 304).
        OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
    });
    app.MapFallback(async context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = 404;
            return;
        }
        context.Response.ContentType = "text/html";
        context.Response.Headers.CacheControl = "no-cache";
        await context.Response.SendFileAsync(Path.Combine(frontendPath, "index.html"));
    });
}

app.Lifetime.ApplicationStarted.Register(() =>
    app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("SkyHelp.Servidor")
        .LogInformation("Servidor SkyHelp iniciado ({Entorno}).", app.Environment.EnvironmentName));
app.Lifetime.ApplicationStopping.Register(() =>
    app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("SkyHelp.Servidor")
        .LogInformation("Servidor SkyHelp detenido."));

app.Run();

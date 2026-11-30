using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkyHelp.Authorization;
using SkyHelp.Context;

namespace SkyHelp.Controllers
{
    // Logs técnicos del sistema (solo lectura, solo administrador). Los escribe el proveedor de
    // logging de SkyHelp.Logging; la paginación se hace en el servidor porque la tabla crece rápido.
    [Authorize(Roles = RoleNames.Administrador)]
    [Route("api/[controller]")]
    [ApiController]
    public class LogsController : ControllerBase
    {
        private const string OrigenPeticiones = "SkyHelp.Peticiones";
        private readonly SkyHelpContext _context;

        public LogsController(SkyHelpContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Lista paginada de logs, del más reciente al más antiguo.
        /// tipo: "peticiones" (llamadas a la API) o "sistema" (todo lo demás).
        /// </summary>
        [HttpGet("ObtenerLogs")]
        public async Task<IActionResult> ObtenerLogs(
            [FromQuery] string? nivel, [FromQuery] string? tipo, [FromQuery] string? texto,
            [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta,
            [FromQuery] int pagina = 1, [FromQuery] int tamano = 25)
        {
            pagina = Math.Max(1, pagina);
            tamano = Math.Clamp(tamano, 5, 100);

            var query = _context.Logs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(nivel))
                query = query.Where(l => l.Nivel == nivel);
            if (string.Equals(tipo, "peticiones", StringComparison.OrdinalIgnoreCase))
                query = query.Where(l => l.Origen == OrigenPeticiones);
            else if (string.Equals(tipo, "sistema", StringComparison.OrdinalIgnoreCase))
                query = query.Where(l => l.Origen != OrigenPeticiones);
            if (!string.IsNullOrWhiteSpace(texto))
            {
                var patron = "%" + texto.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
                query = query.Where(l => EF.Functions.ILike(l.Mensaje, patron)
                                      || (l.Usuario != null && EF.Functions.ILike(l.Usuario, patron))
                                      || (l.DireccionIp != null && EF.Functions.ILike(l.DireccionIp, patron))
                                      || EF.Functions.ILike(l.Origen, patron));
            }
            if (desde.HasValue) query = query.Where(l => l.Fecha >= desde.Value.Date);
            if (hasta.HasValue) query = query.Where(l => l.Fecha < hasta.Value.Date.AddDays(1));

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(l => l.Fecha).ThenByDescending(l => l.IdLog)
                .Skip((pagina - 1) * tamano).Take(tamano)
                .ToListAsync();

            return Ok(new { total, pagina, tamano, items });
        }

        /// <summary>Conteo por nivel en las últimas 24 horas (para las tarjetas de resumen).</summary>
        [HttpGet("Resumen")]
        public async Task<IActionResult> Resumen()
        {
            var desde = DateTime.Now.AddHours(-24);
            var porNivel = await _context.Logs.AsNoTracking()
                .Where(l => l.Fecha >= desde)
                .GroupBy(l => l.Nivel)
                .Select(g => new { nivel = g.Key, total = g.Count() })
                .ToListAsync();
            var lentas = await _context.Logs.AsNoTracking()
                .CountAsync(l => l.Fecha >= desde && l.DuracionMs >= 1000);

            return Ok(new { porNivel, peticionesLentas = lentas });
        }
    }
}

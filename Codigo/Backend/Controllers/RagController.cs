using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SkyHelp.DTOs;
using SkyHelp.Services.Interfaces;
using SkyHelp.Authorization;

namespace SkyHelp.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class RagController : ControllerBase
    {
        private readonly IRagService _ragService;
        private readonly ILogger<RagController> _logger;

        public RagController(IRagService ragService, ILogger<RagController> logger)
        {
            _ragService = ragService;
            _logger = logger;
        }

        [HttpPost("preguntar")]
        [ProducesResponseType(typeof(RespuestaRagDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Preguntar([FromBody] PreguntaRagRequest request, CancellationToken ct)
        {
            var pregunta = request?.Pregunta?.Trim();
            if (string.IsNullOrEmpty(pregunta))
                return BadRequest("Escribe una pregunta.");
            if (pregunta.Length > 500)
                return BadRequest("La pregunta no puede superar 500 caracteres.");

            try
            {
                var esAdmin = User.IsInRole(RoleNames.Administrador);
                return Ok(await _ragService.PreguntarAsync(pregunta, esAdmin, ct));
            }
            catch (HttpRequestException ex) when ((int?)ex.StatusCode == 429)
            {
                _logger.LogWarning("RAG: límite de peticiones del proveedor de IA alcanzado.");
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    "El asistente está ocupado. Intenta de nuevo en un minuto.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en el asistente RAG.");
                return StatusCode(StatusCodes.Status500InternalServerError, "Error al consultar el asistente.");
            }
        }
    }
}
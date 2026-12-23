// IRagService.cs
using SkyHelp.DTOs;

namespace SkyHelp.Services.Interfaces
{
    public interface IRagService
    {
       Task<RespuestaRagDto> PreguntarAsync(string pregunta, bool esAdministrador, CancellationToken ct = default);
    }
}
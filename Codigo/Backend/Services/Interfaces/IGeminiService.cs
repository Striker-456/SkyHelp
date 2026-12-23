// IGeminiService.cs
using SkyHelp.DTOs;

namespace SkyHelp.Services.Interfaces
{
    public interface IGeminiService
    {
        Task<string> GenerarRespuestaAsync(string pregunta, IReadOnlyList<FragmentoKb> fragmentos, CancellationToken ct = default);
    }
}

using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Npgsql;
using SkyHelp.DTOs;
using SkyHelp.Services.Interfaces;

namespace SkyHelp.Services
{
    public class RagService : IRagService
    {
        public const string ClienteHttp = "voyage";
        private const int TopK = 8;

        private readonly IHttpClientFactory _http;
        private readonly IGeminiService _gemini;
        private readonly IConfiguration _config;

        public RagService(IHttpClientFactory http, IGeminiService gemini, IConfiguration config)
        {
            _http = http;
            _gemini = gemini;
            _config = config;
        }

        public async Task<RespuestaRagDto> PreguntarAsync(string pregunta, bool esAdministrador, CancellationToken ct = default)
        {
         var vector = await EmbeberConsultaAsync(pregunta, ct);
         var fragmentos = await BuscarFragmentosAsync(vector, esAdministrador, ct);

            if (fragmentos.Count == 0)
                return new RespuestaRagDto { Respuesta = "No tengo información para responder eso por ahora." };

            var respuesta = await _gemini.GenerarRespuestaAsync(pregunta, fragmentos, ct);
            
            if (respuesta.TrimStart().StartsWith("[CHARLA]", StringComparison.OrdinalIgnoreCase))
            {
                var textoCharla = respuesta.Replace("[CHARLA]", "", StringComparison.OrdinalIgnoreCase).Trim();
                return new RespuestaRagDto { Respuesta = textoCharla };
            }
                        if (respuesta.Contains("SIN_INFO", StringComparison.OrdinalIgnoreCase))
                return new RespuestaRagDto
                {
                    Respuesta = "No tengo esa información en mi base de conocimiento. Te sugiero crear un ticket o contactar al administrador para recibir ayuda."
                };
            return new RespuestaRagDto
            {   
                Respuesta = respuesta,
                Fuentes = fragmentos.Select(f => f.Fuente).Distinct().ToList()
            };
        }

        // La base de conocimiento puede vivir en otra base: ConnectionStrings:Rag (si existe) o la principal.
        private async Task<List<FragmentoKb>> BuscarFragmentosAsync(string vector, bool esAdministrador, CancellationToken ct)
        {
            var cs = _config["ConnectionStrings:Rag"] ?? _config["ConnectionStrings:SQL"];
            if (string.IsNullOrWhiteSpace(cs))
                throw new InvalidOperationException("Falta la cadena de conexión de la base de conocimiento.");

            await using var conn = new NpgsqlConnection(cs);
            await conn.OpenAsync(ct);
            await using var cmd = new NpgsqlCommand(
                "select fuente, contenido from kb_chunks " +
                "where audiencia = 'todos' or @admin " +
                "order by embedding <=> cast(@v as vector) limit " + TopK, conn);
            cmd.Parameters.AddWithValue("v", vector);
            cmd.Parameters.AddWithValue("admin", esAdministrador);
            var lista = new List<FragmentoKb>();
            await using var rd = await cmd.ExecuteReaderAsync(ct);
            while (await rd.ReadAsync(ct))
                lista.Add(new FragmentoKb { Fuente = rd.GetString(0), Contenido = rd.GetString(1) });
            return lista;
        }

        // Devuelve el vector en el formato de texto de pgvector: [0.1,0.2,...]
        private async Task<string> EmbeberConsultaAsync(string pregunta, CancellationToken ct)
        {
            var apiKey = _config["Voyage:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new InvalidOperationException("Falta configurar Voyage:ApiKey.");
            var modelo = _config["Voyage:Modelo"] ?? "voyage-4-lite";

            var cuerpo = new { input = new[] { pregunta }, model = modelo, input_type = "query" };
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.voyageai.com/v1/embeddings");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            req.Content = new StringContent(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");

            using var resp = await _http.CreateClient(ClienteHttp).SendAsync(req, ct);
            var json = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"Voyage respondió {(int)resp.StatusCode}.", null, resp.StatusCode);

            using var doc = JsonDocument.Parse(json);
            var numeros = doc.RootElement.GetProperty("data")[0].GetProperty("embedding")
                .EnumerateArray()
                .Select(x => x.GetSingle().ToString("R", CultureInfo.InvariantCulture));
            return "[" + string.Join(",", numeros) + "]";
        }
    }
}
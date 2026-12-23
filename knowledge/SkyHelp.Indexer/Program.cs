using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Npgsql;
using Pgvector;

const int MaxChars = 1000;
const int Lote = 32;
const string Modelo = "voyage-4-lite";
string[] audiencias = { "todos", "administrador" };

var config = new ConfigurationBuilder()
    .AddUserSecrets("3e15eff5-97ac-4874-870a-73a81f211530")
    .Build();
var voyageKey = config["Voyage:ApiKey"] ?? Environment.GetEnvironmentVariable("VOYAGE_API_KEY");
var cs = config["ConnectionStrings:Rag"] ?? Environment.GetEnvironmentVariable("SUPABASE_DB_CONNECTION");
if (string.IsNullOrWhiteSpace(voyageKey)) { Console.WriteLine("Falta la variable VOYAGE_API_KEY"); return 1; }
if (string.IsNullOrWhiteSpace(cs)) { Console.WriteLine("Falta la variable SUPABASE_DB_CONNECTION"); return 1; }

var raiz = args.Length > 0 ? args[0] : "..";
var chunks = new List<(string Fuente, string Audiencia, string Contenido)>();

foreach (var aud in audiencias)
{
    var carpeta = Path.Combine(raiz, aud);
    if (!Directory.Exists(carpeta)) { Console.WriteLine($"No existe la carpeta: {carpeta}"); return 1; }
    foreach (var archivo in Directory.GetFiles(carpeta, "*.md").OrderBy(f => f))
        foreach (var texto in Dividir(File.ReadAllText(archivo, Encoding.UTF8)))
            chunks.Add((Path.GetFileName(archivo), aud, texto));
}
Console.WriteLine($"Fragmentos a indexar: {chunks.Count}");

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", voyageKey);

var vectores = new List<float[]>();
for (int i = 0; i < chunks.Count; i += Lote)
{
    var textos = chunks.Skip(i).Take(Lote).Select(c => c.Contenido).ToArray();
    vectores.AddRange(await Embeber(http, textos));
    Console.WriteLine($"Embeddings: {Math.Min(i + Lote, chunks.Count)}/{chunks.Count}");
}

var builder = new NpgsqlDataSourceBuilder(cs);
builder.UseVector();
await using var ds = builder.Build();
await using var conn = await ds.OpenConnectionAsync();
await using var tx = await conn.BeginTransactionAsync();

await using (var limpiar = new NpgsqlCommand("truncate table kb_chunks restart identity", conn, tx))
    await limpiar.ExecuteNonQueryAsync();

for (int i = 0; i < chunks.Count; i++)
{
    await using var cmd = new NpgsqlCommand(
        "insert into kb_chunks (fuente, audiencia, contenido, embedding) values (@f, @a, @c, @e)", conn, tx);
    cmd.Parameters.AddWithValue("f", chunks[i].Fuente);
    cmd.Parameters.AddWithValue("a", chunks[i].Audiencia);
    cmd.Parameters.AddWithValue("c", chunks[i].Contenido);
    cmd.Parameters.AddWithValue("e", new Vector(vectores[i]));
    await cmd.ExecuteNonQueryAsync();
}
await tx.CommitAsync();
Console.WriteLine($"Listo: {chunks.Count} fragmentos guardados en kb_chunks.");
return 0;

static IEnumerable<string> Dividir(string md)
{
    var lineas = md.Replace("\r\n", "\n").Split('\n');
    var titulo = lineas.FirstOrDefault(l => l.StartsWith("# "))?[2..].Trim() ?? "";
    var secciones = new List<(string Encabezado, List<string> Lineas)>();
    var encabezado = "";
    var actual = new List<string>();

    foreach (var l in lineas)
    {
        if (l.StartsWith("# ")) continue;
        if (l.StartsWith("## "))
        {
            if (actual.Any(x => x.Trim().Length > 0)) secciones.Add((encabezado, actual));
            encabezado = l[3..].Trim();
            actual = new List<string>();
        }
        else actual.Add(l);
    }
    if (actual.Any(x => x.Trim().Length > 0)) secciones.Add((encabezado, actual));

    foreach (var (enc, ls) in secciones)
    {
        var prefijo = string.IsNullOrEmpty(enc) ? titulo : $"{titulo} — {enc}";
        var sb = new StringBuilder();
        foreach (var l in ls)
        {
            if (sb.Length + l.Length > MaxChars && sb.Length > 0)
            {
                yield return prefijo + "\n" + sb.ToString().Trim();
                sb.Clear();
            }
            sb.AppendLine(l);
        }
        if (sb.ToString().Trim().Length > 0) yield return prefijo + "\n" + sb.ToString().Trim();
    }
}

static async Task<List<float[]>> Embeber(HttpClient http, string[] textos)
{
    var cuerpo = JsonSerializer.Serialize(new { input = textos, model = Modelo, input_type = "document" });
    for (int intento = 1; intento <= 5; intento++)
    {
        using var contenido = new StringContent(cuerpo, Encoding.UTF8, "application/json");
        using var resp = await http.PostAsync("https://api.voyageai.com/v1/embeddings", contenido);
        var json = await resp.Content.ReadAsStringAsync();
        if ((int)resp.StatusCode == 429)
        {
            Console.WriteLine("Límite de Voyage alcanzado, esperando 25 segundos...");
            await Task.Delay(25000);
            continue;
        }
        if (!resp.IsSuccessStatusCode) throw new Exception($"Voyage respondió {(int)resp.StatusCode}");
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("data").EnumerateArray()
            .OrderBy(d => d.GetProperty("index").GetInt32())
            .Select(d => d.GetProperty("embedding").EnumerateArray().Select(x => x.GetSingle()).ToArray())
            .ToList();
    }
    throw new Exception("Voyage sigue limitando las peticiones.");
}
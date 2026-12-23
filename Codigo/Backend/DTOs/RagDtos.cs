namespace SkyHelp.DTOs
{
    public class PreguntaRagRequest
    {
        public string Pregunta { get; set; } = "";
    }

    public class RespuestaRagDto
    {
        public string Respuesta { get; set; } = "";
        public List<string> Fuentes { get; set; } = new();
    }

    // Resultado de la búsqueda en kb_chunks (los nombres coinciden con los alias SQL)
    public class FragmentoKb
    {
        public string Fuente { get; set; } = "";
        public string Contenido { get; set; } = "";
    }
}
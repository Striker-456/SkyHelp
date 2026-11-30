using System.ComponentModel.DataAnnotations;

namespace SkyHelp.Models
{
    /// <summary>
    /// Registro técnico del sistema (peticiones a la API, advertencias y errores).
    /// A diferencia de <see cref="Auditoria"/>, que guarda las acciones de negocio de los usuarios,
    /// aquí queda lo que ocurre en el servidor.
    /// </summary>
    public class LogSistema
    {
        public long IdLog { get; set; }

        public DateTime Fecha { get; set; }

        /// <summary>Información, Advertencia, Error o Crítico.</summary>
        [StringLength(20)]
        public string Nivel { get; set; } = string.Empty;

        /// <summary>Componente que generó el registro (p. ej. SkyHelp.Peticiones).</summary>
        [StringLength(200)]
        public string Origen { get; set; } = string.Empty;

        public string Mensaje { get; set; } = string.Empty;

        public string? Excepcion { get; set; }

        /// <summary>Correo del usuario autenticado, si la acción ocurrió dentro de una petición con sesión.</summary>
        [StringLength(100)]
        public string? Usuario { get; set; }

        /// <summary>IP real del cliente (ver Seguridad/IpCliente).</summary>
        [StringLength(45)]
        public string? DireccionIp { get; set; }

        [StringLength(10)]
        public string? Metodo { get; set; }

        [StringLength(300)]
        public string? Ruta { get; set; }

        public int? CodigoEstado { get; set; }

        public int? DuracionMs { get; set; }
    }
}

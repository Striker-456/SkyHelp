using System.ComponentModel.DataAnnotations;

namespace SkyHelp.DTOs.Auth
{
    // Entrada: solicitud del enlace temporal de restablecimiento.
    public record SolicitarRestablecimientoRequest(
        [Required, EmailAddress, StringLength(100)] string Correo);

    // Entrada: consumo del token del enlace y definición de la nueva contraseña.
    public record RestablecerContrasenaRequest(
        [Required] string Token,
        [Required, StringLength(72)] string NuevaContrasena);
}

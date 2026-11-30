using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SkyHelp.Authorization;
using SkyHelp.Services.Security;
using SkyHelp.Context;
using SkyHelp.DTOs.Auth;
using SkyHelp.Models;
using SkyHelp.Repositories.Interfaces;
using SkyHelp.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
// Si esta mierda funciona no la vuelvo a tocar.
namespace SkyHelp.Controllers
{

    [EnableRateLimiting("auth")]
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IUsuariosRepository _usuariosRepository;
        private readonly IConfiguration _configuration;
        private readonly SkyHelpContext _context;
        private readonly IAuditoriaService _auditoriaService;
        private readonly IPasswordResetService _passwordResetService;

        public AuthController(IUsuariosRepository usuariosRepository, IConfiguration configuration, SkyHelpContext context,
            IAuditoriaService auditoriaService, IPasswordResetService passwordResetService)
        {
            _usuariosRepository = usuariosRepository;
            _configuration = configuration;
            _context = context;
            _auditoriaService = auditoriaService;
            _passwordResetService = passwordResetService;
        }

        private string? ObtenerIp() => HttpContext.Connection.RemoteIpAddress?.ToString();

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(idStr, out var idUsuario))
            {
                await _auditoriaService.RegistrarAsync(idUsuario, "Cierre de sesión", "Auth", idUsuario,
                    $"Cierre de sesión de {User.Identity?.Name}.", ObtenerIp());
            }
            return Ok();
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login(Login login)
        {
            return await LoginInternal(login, requiredRoleName: null);
        }

        [HttpPost("login-admin")]
        public async Task<IActionResult> LoginAdmin([FromBody] Login login)
        {
            return await LoginInternal(login, requiredRoleName: RoleNames.Administrador);
        }

        [HttpPost("login-usuario")]
        public async Task<IActionResult> LoginUsuario([FromBody] Login login)
        {
            return await LoginInternal(login, requiredRoleName: RoleNames.Usuario);
        }

        [HttpPost("login-cliente")]
        public async Task<IActionResult> LoginCliente([FromBody] Login login)
        {
            return await LoginInternal(login, requiredRoleName: RoleNames.Usuario);
        }

        [HttpPost("login-tecnico")]
        public async Task<IActionResult> LoginTecnico([FromBody] Login login)
        {
            return await LoginInternal(login, requiredRoleName: RoleNames.Tecnico);
        }

        [HttpPost("login-domiciliario")]
        public async Task<IActionResult> LoginDomiciliario([FromBody] Login login)
        {
            return await LoginInternal(login, requiredRoleName: RoleNames.Domiciliario);
        }

        // ------------------------------------------------------- RESTABLECIMIENTO DE CONTRASEÑA
        // (Rate limit "auth" heredado del atributo de la clase.)

        /// <summary>
        /// Paso 1: solicita un enlace temporal de restablecimiento.
        /// Responde SIEMPRE 200 con el mismo mensaje, exista o no la cuenta,
        /// para no permitir enumeración de usuarios (OWASP WSTG-IDNT-04).
        /// </summary>
        [AllowAnonymous]
        [HttpPost("SolicitarRestablecimiento")]
        public async Task<IActionResult> SolicitarRestablecimiento([FromBody] SolicitarRestablecimientoRequest request)
        {
            try
            {
                if (request == null || string.IsNullOrWhiteSpace(request.Correo))
                    return BadRequest("El correo electrónico es obligatorio.");

                await _passwordResetService.GenerarTokenAsync(request.Correo, ObtenerIp());

                return Ok(new
                {
                    mensaje = "Si el correo está registrado, recibirás un enlace para restablecer tu contraseña en unos minutos."
                });
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    "No se pudo procesar la solicitud en este momento. Inténtalo más tarde.");
            }
        }

        /// <summary>
        /// Paso 2: consume el token del enlace y establece la nueva contraseña (política robusta).
        /// </summary>
        [AllowAnonymous]
        [HttpPost("RestablecerContrasena")]
        public async Task<IActionResult> RestablecerContrasena([FromBody] RestablecerContrasenaRequest request)
        {
            try
            {
                if (request == null || string.IsNullOrWhiteSpace(request.Token))
                    return BadRequest("El token es obligatorio.");

                var error = await _passwordResetService.RestablecerContrasenaAsync(request.Token, request.NuevaContrasena);
                if (error != null) return BadRequest(error);

                return Ok("Contraseña restablecida correctamente. Ya puedes iniciar sesión.");
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Error al restablecer la contraseña.");
            }
        }

        private async Task<IActionResult> LoginInternal(Login login, string? requiredRoleName)
        {
            if (login == null || string.IsNullOrEmpty(login.Correo) || string.IsNullOrEmpty(login.Contrasena))
                return BadRequest("El correo electrónico y la contraseña son obligatorios.");

            var usuario = await _usuariosRepository.ObtenerUsuarioPorCorreo(login.Correo);
            if (usuario == null)
                return Unauthorized();

            if (!Seguridad.Verificar(login.Contrasena, usuario.Contrasena))
                return Unauthorized("Credenciales inválidas.");

            // Estos mensajes solo se muestran tras validar la contraseña: no permiten enumerar cuentas.
            if (usuario.FechaEliminacion != null)
                return Unauthorized("Esta cuenta fue eliminada. Contacta al administrador.");
            if (!string.Equals(usuario.EstadoCuenta, "Activo", StringComparison.OrdinalIgnoreCase))
                return Unauthorized("Esta cuenta está inactiva. Contacta al administrador.");

            // Migración silenciosa: si la contraseña todavía está en el formato SHA-256 legado,
            // se re-hashea con BCrypt ahora que sabemos que la contraseña en texto plano es correcta.
            if (Seguridad.EsHashLegado(usuario.Contrasena))
            {
                usuario.Contrasena = login.Contrasena;
                await _usuariosRepository.ActualizarUsuario(usuario);
            }

            var rol = await _context.Roles.FirstOrDefaultAsync(r => r.IDRol == usuario.IdRol);
            if (rol == null || string.IsNullOrWhiteSpace(rol.NombreRol))
                return Unauthorized("No se encontró el rol del usuario.");

            var jwtRole = RoleClaimMapper.ToJwtRole(rol.NombreRol);

            if (!string.IsNullOrWhiteSpace(requiredRoleName))
            {
                if (!string.Equals(jwtRole, requiredRoleName, StringComparison.Ordinal))
                    return Unauthorized($"El usuario no tiene el rol requerido: {requiredRoleName}.");
            }

            // Keep encoding consistent with Program.cs (Jwt:Key)
            var secretKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(_configuration["Jwt:Key"]));
            var signinCredentials = new SigningCredentials(secretKey, SecurityAlgorithms.HmacSha256);

            var tokenOptions = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
                    new Claim(ClaimTypes.Name, usuario.Correo),
                    new Claim("nombreCompleto", usuario.NombreCompleto ?? usuario.NombreUsuarios ?? usuario.Correo),
                    new Claim(ClaimTypes.Role, jwtRole)
                },
                expires: DateTime.Now.AddMinutes(30),
                signingCredentials: signinCredentials
            );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(tokenOptions);

            await _auditoriaService.RegistrarAsync(usuario.IdUsuario, "Inicio de sesión", "Auth", usuario.IdUsuario,
                $"Inicio de sesión exitoso como {jwtRole}.", ObtenerIp());

            return Ok(new { Token = tokenString, Role = jwtRole });
        }
    }
}




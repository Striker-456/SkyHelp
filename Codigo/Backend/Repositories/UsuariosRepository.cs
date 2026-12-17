using Microsoft.EntityFrameworkCore;
using SkyHelp;
using SkyHelp.Context;
using SkyHelp.Services.Security;
using SkyHelp.Models;
using SkyHelp.Repositories.Interfaces;
using System.Linq.Expressions;
namespace SkyHelp.Repositories

{
    public class UsuariosRepository : IUsuariosRepository
    {
        private readonly SkyHelpContext _context;
        private readonly ILogger<UsuariosRepository> _logger;
        public UsuariosRepository(SkyHelpContext context, ILogger<UsuariosRepository> logger)
        {
            _context = context;
            _logger = logger;
        }
        public async Task<Usuarios> ObtenerUsuario(Guid id)
        {
            return await _context.Usuarios.FirstOrDefaultAsync(x => x.IdUsuario == id);
        }

        public async Task<Usuarios> ObtenerUsuarioPorCorreo(string Correo)
        {
            // Sin distinguir mayúsculas (PostgreSQL compara con mayúsculas): evita cuentas duplicadas
            // tipo "Ana@x.com" / "ana@x.com" y que el login falle por una mayúscula.
            if (string.IsNullOrWhiteSpace(Correo)) return null;
            var correoNormalizado = Correo.Trim().ToLower();
            return await _context.Usuarios.FirstOrDefaultAsync(x => x.Correo.ToLower() == correoNormalizado);
        }

        public async Task<List<Usuarios>> ObtenerUsuarios()
        {
            return await _context.Usuarios.Where(u => u.FechaEliminacion == null).ToListAsync();
        }

        public async Task<List<Usuarios>> ObtenerUsuariosEliminados()
        {
            return await _context.Usuarios
                .Where(u => u.FechaEliminacion != null)
                .OrderByDescending(u => u.FechaEliminacion)
                .ToListAsync();
        }

        public async Task<bool> EliminarUsuario(Guid id)
        {
            try
            {
                // Borrado lógico. El borrado físico anterior fallaba con un error de llave foránea
                // (borraba los tickets del usuario pero no sus Pedidos/Evaluaciones/Notificaciones/
                // ProgresoTickets) y además destruía el historial de auditoría. Ahora solo se marca
                // la fecha de eliminación; el registro y todo su historial se conservan.
                var usuarioExistente = await _context.Usuarios.FirstOrDefaultAsync(x => x.IdUsuario == id);
                if (usuarioExistente == null || usuarioExistente.FechaEliminacion != null)
                    return false;

                usuarioExistente.FechaEliminacion = DateTime.Now;

                // Los tokens de restablecimiento pendientes dejan de tener sentido.
                var tokens = await _context.PasswordResetTokens
                    .Where(t => t.IdUsuario == id && t.FechaUso == null)
                    .ToListAsync();
                _context.PasswordResetTokens.RemoveRange(tokens);

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar el usuario {IdUsuario}", id);
                throw;
            }
        }

        public async Task<List<Usuarios>> RestaurarUsuarios(IEnumerable<Guid> ids)
        {
            try
            {
                var lista = ids.Distinct().ToList();
                var usuarios = await _context.Usuarios
                    .Where(u => lista.Contains(u.IdUsuario) && u.FechaEliminacion != null)
                    .ToListAsync();

                foreach (var u in usuarios)
                    u.FechaEliminacion = null;

                await _context.SaveChangesAsync();
                return usuarios;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al restaurar usuarios");
                throw;
            }
        }

        public async Task<bool> ActualizarUsuario( Usuarios usuario)
        {
            try
            {
                var usuarioExistente = await _context.Usuarios.FirstOrDefaultAsync(x => x.IdUsuario == usuario.IdUsuario);
                if (usuarioExistente == null)
                {
                    throw new Exception("Usuario para actualizar no existe");
                }

                usuarioExistente.NombreUsuarios = usuario.NombreUsuarios;
                usuarioExistente.IdRol = usuario.IdRol;
                usuarioExistente.NombreCompleto = usuario.NombreCompleto;
                usuarioExistente.Correo = usuario.Correo;
                usuarioExistente.EstadoCuenta = usuario.EstadoCuenta;
                usuarioExistente.Telefono = usuario.Telefono;

                if (!string.IsNullOrWhiteSpace(usuario.Contrasena))
                {
                    usuarioExistente.Contrasena = Seguridad.Hashear(usuario.Contrasena);
                }

                _context.Usuarios.Update(usuarioExistente);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el usuario {IdUsuario}", usuario.IdUsuario);
                throw;
            }
        }

        public async Task<bool> CrearUsuario(Usuarios usuario)
        {
            try
            {
                usuario.Contrasena = Seguridad.Hashear(usuario.Contrasena);

                if (usuario.IdUsuario == Guid.Empty)
                {
                    usuario.IdUsuario = Guid.NewGuid();
                }

                _context.Usuarios.Add(usuario);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear el usuario {Correo}", usuario.Correo);
                throw; // propaga la excepción original con todo el inner exception
            }
        }
    }
}

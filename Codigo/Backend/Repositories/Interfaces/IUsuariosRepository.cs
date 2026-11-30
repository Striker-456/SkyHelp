
using SkyHelp.Models;

namespace SkyHelp.Repositories.Interfaces
{
    public interface IUsuariosRepository
    {
        Task<List<Usuarios>> ObtenerUsuarios();

        Task<Usuarios> ObtenerUsuario(Guid id);
        Task<Usuarios> ObtenerUsuarioPorCorreo(string Correo);

        Task<bool> CrearUsuario(Usuarios usuario);                                                          

        Task<bool> ActualizarUsuario(Usuarios usuario);

        Task<bool> EliminarUsuario(Guid id);

        Task<List<Usuarios>> ObtenerUsuariosEliminados();

        Task<List<Usuarios>> RestaurarUsuarios(IEnumerable<Guid> ids);
    }
}

using SkyHelp.DTOs.Auditoria;
using SkyHelp.Models;
using SkyHelp.Repositories.Interfaces;
using SkyHelp.SeguridadRed;
using SkyHelp.Services.Interfaces;

namespace SkyHelp.Services
{
    public class AuditoriaService : IAuditoriaService
    {
        private readonly IAuditoriaRepository _auditoriaRepository;
        private readonly IHttpContextAccessor _accesor;

        // La IP se toma de la petición en curso: los controladores no tienen que pasarla.
        public AuditoriaService(IAuditoriaRepository auditoriaRepository, IHttpContextAccessor accesor)
        {
            _auditoriaRepository = auditoriaRepository;
            _accesor = accesor;
        }

        public async Task RegistrarAsync(Guid idUsuario, string tipoEvento, string tablaAfectada, Guid idRegistro, string descripcion)
        {
            var auditoria = new Auditoria
            {
                IDUsuario = idUsuario,
                TipoEvento = tipoEvento,
                TablaAfectada = tablaAfectada,
                IDRegistro = idRegistro,
                Descripcion = descripcion.Length > 300 ? descripcion[..300] : descripcion,
                FechaEvento = DateTime.Now,
                DireccionIp = IpCliente.Obtener(_accesor.HttpContext)
            };

            // No debe interrumpir la operación que originó el evento si el registro de auditoría falla.
            await _auditoriaRepository.CrearAuditoria(auditoria);
        }

        public async Task<List<AuditoriaDto>> ObtenerAsync(AuditoriaFiltroDto filtro)
        {
            var lista = await _auditoriaRepository.ObtenerAuditorias(filtro.Usuario, filtro.Accion, filtro.Modulo, filtro.Desde, filtro.Hasta);
            return lista.Select(MapearDto).ToList();
        }

        public async Task<AuditoriaDto?> ObtenerPorIdAsync(Guid id)
        {
            var auditoria = await _auditoriaRepository.ObtenerAuditoriaPorID(id);
            return auditoria == null ? null : MapearDto(auditoria);
        }

        private static AuditoriaDto MapearDto(Auditoria a) => new()
        {
            Id = a.IDLog,
            FechaEvento = a.FechaEvento,
            IdUsuario = a.IDUsuario,
            Usuario = a.Usuario?.NombreCompleto ?? a.Usuario?.NombreUsuarios ?? a.Usuario?.Correo ?? "Desconocido",
            TipoEvento = a.TipoEvento,
            TablaAfectada = a.TablaAfectada,
            Descripcion = a.Descripcion,
            DireccionIp = a.DireccionIp,
            IdRegistro = a.IDRegistro
        };
    }
}

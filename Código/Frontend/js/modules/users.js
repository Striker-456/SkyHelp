// js/modules/users.js
// Métodos para gestión de usuarios

// Escapa texto antes de insertarlo en el HTML generado (nombres/correos los escribe el usuario).
const escaparHtmlUsuarios = (valor) => String(valor ?? '').replace(/[&<>"']/g, c => ({
    '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
}[c]));

const formatearFechaEliminacion = (fecha) => {
    if (!fecha) return '';
    const d = new Date(fecha);
    if (isNaN(d)) return '';
    const dd = String(d.getDate()).padStart(2, '0');
    const mm = String(d.getMonth() + 1).padStart(2, '0');
    const hh = String(d.getHours()).padStart(2, '0');
    const mi = String(d.getMinutes()).padStart(2, '0');
    return `${dd}/${mm}/${d.getFullYear()} ${hh}:${mi}`;
};

AplicacionSkyHelp.prototype.obtenerContenidoUsuarios = async function() {
    if (!this.pestanaUsuarios) this.pestanaUsuarios = 'activos';

    try {
        const [usuarios, roles, eliminados] = await Promise.all([
            Api.getUsuarios(), Api.getRoles(), Api.getUsuariosEliminados()
        ]);
        datosSkyHelp.usuarios = usuarios || [];
        datosSkyHelp.roles = roles || [];
        datosSkyHelp.usuariosEliminados = eliminados || [];
    } catch (e) {
        datosSkyHelp.usuarios = datosSkyHelp.usuarios || [];
        datosSkyHelp.roles = datosSkyHelp.roles || [];
        datosSkyHelp.usuariosEliminados = datosSkyHelp.usuariosEliminados || [];
        this.mostrarToast('Error al cargar usuarios: ' + e.message, 'error');
    }

    const getNombreRol = (idRol) => {
        const rol = datosSkyHelp.roles.find(r => r.idRol === idRol);
        return rol ? rol.nombreRol : idRol;
    };

    const eliminados = datosSkyHelp.usuariosEliminados;
    const enEliminados = this.pestanaUsuarios === 'eliminados';

    const tablaActivos = `
                <div class="contenedor-tabla">
                    <table>
                        <thead>
                            <tr>
                                <th>Nombre</th>
                                <th>Email</th>
                                <th>Rol</th>
                                <th>Estado</th>
                                <th>Acciones</th>
                            </tr>
                        </thead>
                        <tbody>
                            ${datosSkyHelp.usuarios.length === 0 ? `
                                <tr><td colspan="5" class="usuarios-vacio">No hay usuarios.</td></tr>
                            ` : datosSkyHelp.usuarios.map(usuario => {
                                const activo = (usuario.estadoCuenta || '').toLowerCase() === 'activo';
                                const nombre = usuario.nombreCompleto || usuario.nombreUsuarios || '';
                                const esYo = usuario.idUsuario === this.usuarioActual?.id;
                                return `
                                <tr>
                                    <td><strong>${escaparHtmlUsuarios(nombre)}</strong></td>
                                    <td>${escaparHtmlUsuarios(usuario.correo)}</td>
                                    <td><span class="insignia-estado insignia-azul">${escaparHtmlUsuarios(getNombreRol(usuario.idRol))}</span></td>
                                    <td><span class="insignia-estado ${activo ? 'insignia-verde' : 'insignia-rojo'}">${activo ? 'Activo' : 'Inactivo'}</span></td>
                                    <td>
                                        <div class="acciones-ticket">
                                            <button class="btn btn-primario" style="padding:0.5rem 1rem;font-size:0.8125rem;" onclick="aplicacion.mostrarModalEditarUsuario('${usuario.idUsuario}')">Editar</button>
                                            ${esYo ? '' : `
                                            <button class="btn btn-secundario" style="padding:0.5rem 1rem;font-size:0.8125rem;background:#ef4444;color:white;border-color:#ef4444;" onclick="aplicacion.confirmarEliminarUsuario('${usuario.idUsuario}')">
                                                Eliminar
                                            </button>`}
                                        </div>
                                    </td>
                                </tr>`;
                            }).join('')}
                        </tbody>
                    </table>
                </div>`;

    const tablaEliminados = `
                <div class="barra-eliminados">
                    <label class="seleccionar-todos-eliminados">
                        <input type="checkbox" id="chk-todos-eliminados" onchange="aplicacion.alternarTodosEliminados(this.checked)" ${eliminados.length === 0 ? 'disabled' : ''}>
                        <span>
                            <strong>Todos los eliminados</strong>
                            <small id="contador-eliminados">0 de ${eliminados.length} seleccionado(s)</small>
                        </span>
                    </label>
                    <button class="btn btn-primario btn-restaurar" id="btn-restaurar-seleccionados" onclick="aplicacion.restaurarUsuariosSeleccionados()" disabled>
                        <svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M3 7v6h6"/><path d="M3 13a9 9 0 1 0 3-7.7L3 8"/></svg>
                        Restaurar seleccionados
                    </button>
                </div>
                <div class="contenedor-tabla">
                    <table class="tabla-eliminados">
                        <thead>
                            <tr>
                                <th style="width:3rem;"></th>
                                <th>Usuario</th>
                                <th>Rol</th>
                                <th>Eliminado</th>
                                <th>Acciones</th>
                            </tr>
                        </thead>
                        <tbody>
                            ${eliminados.length === 0 ? `
                                <tr><td colspan="5" class="usuarios-vacio">No hay usuarios eliminados.</td></tr>
                            ` : eliminados.map(usuario => `
                                <tr>
                                    <td><input type="checkbox" class="chk-eliminado" value="${usuario.idUsuario}" onchange="aplicacion.actualizarSeleccionEliminados()"></td>
                                    <td>
                                        <strong>${escaparHtmlUsuarios(usuario.nombreCompleto || usuario.nombreUsuarios || '')}</strong>
                                        <div class="usuario-correo">${escaparHtmlUsuarios(usuario.correo)}</div>
                                    </td>
                                    <td><span class="insignia-estado insignia-rojo">${escaparHtmlUsuarios(getNombreRol(usuario.idRol))}</span></td>
                                    <td class="fecha-eliminado">${formatearFechaEliminacion(usuario.fechaEliminacion)}</td>
                                    <td>
                                        <button class="btn btn-secundario" style="padding:0.4rem 0.9rem;font-size:0.8125rem;" onclick="aplicacion.restaurarUsuarios(['${usuario.idUsuario}'])">Restaurar</button>
                                    </td>
                                </tr>
                            `).join('')}
                        </tbody>
                    </table>
                </div>`;

    return `
        <div class="deslizar-arriba">
            <div class="encabezado-tickets">
                <h3>Gestión de Usuarios</h3>
                <button class="btn btn-primario" onclick="aplicacion.mostrarModalNuevoUsuario()">Nuevo Usuario</button>
            </div>

            <div class="tarjeta">
                <div class="encabezado-usuarios">
                    <div class="pestanas-usuarios">
                        <button class="pestana-usuarios ${enEliminados ? '' : 'activa'}" onclick="aplicacion.cambiarPestanaUsuarios('activos')">Usuarios</button>
                        <button class="pestana-usuarios ${enEliminados ? 'activa' : ''}" onclick="aplicacion.cambiarPestanaUsuarios('eliminados')">Eliminados (${eliminados.length})</button>
                    </div>
                    <p class="nota-usuarios">
                        <strong>Estado:</strong> si está Inactivo, la persona no puede ingresar (conserva sus datos).
                        <strong>Eliminar:</strong> la saca de la lista y no podrá ingresar. No se borra su historial: se restaura desde “Eliminados”.
                    </p>
                </div>
                ${enEliminados ? tablaEliminados : tablaActivos}
            </div>
        </div>
    `;
};

AplicacionSkyHelp.prototype.cambiarPestanaUsuarios = function(pestana) {
    this.pestanaUsuarios = pestana;
    this.cargarContenido('usuarios');
};

AplicacionSkyHelp.prototype.alternarTodosEliminados = function(marcado) {
    document.querySelectorAll('.chk-eliminado').forEach(chk => { chk.checked = marcado; });
    this.actualizarSeleccionEliminados();
};

AplicacionSkyHelp.prototype.actualizarSeleccionEliminados = function() {
    const todos = document.querySelectorAll('.chk-eliminado');
    const marcados = document.querySelectorAll('.chk-eliminado:checked');
    const contador = document.getElementById('contador-eliminados');
    const boton = document.getElementById('btn-restaurar-seleccionados');
    const chkTodos = document.getElementById('chk-todos-eliminados');

    if (contador) contador.textContent = `${marcados.length} de ${todos.length} seleccionado(s)`;
    if (boton) boton.disabled = marcados.length === 0;
    if (chkTodos) {
        chkTodos.checked = todos.length > 0 && marcados.length === todos.length;
        chkTodos.indeterminate = marcados.length > 0 && marcados.length < todos.length;
    }
};

AplicacionSkyHelp.prototype.restaurarUsuariosSeleccionados = function() {
    const ids = [...document.querySelectorAll('.chk-eliminado:checked')].map(chk => chk.value);
    if (ids.length === 0) {
        this.mostrarToast('Selecciona al menos un usuario', 'advertencia');
        return;
    }
    this.restaurarUsuarios(ids);
};

AplicacionSkyHelp.prototype.restaurarUsuarios = async function(ids) {
    try {
        const respuesta = await Api.restaurarUsuarios(ids);
        const n = respuesta?.restaurados ?? ids.length;
        this.mostrarToast(`✅ ${n} usuario(s) restaurado(s)`);
        this.cargarContenido('usuarios');
    } catch (e) {
        this.mostrarToast('Error al restaurar: ' + e.message, 'error');
    }
};

AplicacionSkyHelp.prototype.mostrarModalNuevoUsuario = function() {
    const contenido = `
        <div class="modal-encabezado">
            <h3>Nuevo Usuario</h3>
            <button class="btn-cerrar-modal" onclick="aplicacion.cerrarModal()">✕</button>
        </div>
        <form onsubmit="aplicacion.guardarNuevoUsuario(event)">
            <div class="modal-cuerpo">
                <div class="fila-formulario">
                    <div class="grupo-formulario">
                        <label>Nombre Completo *</label>
                        <input type="text" name="nombre" placeholder="Nombre completo" required>
                    </div>
                    <div class="grupo-formulario">
                        <label>Rol *</label>
                        <select name="rol" id="nuevo-usuario-rol" required>
                            <option value="">Seleccionar rol</option>
                            <option value="administrador">Administrador</option>
                            <option value="tecnico">Técnico</option>
                            <option value="cliente">Cliente</option>
                            <option value="domiciliario">Domiciliario</option>
                        </select>
                    </div>
                </div>
                <div class="grupo-formulario">
                    <label>Correo Electrónico *</label>
                    <input type="email" name="correo" placeholder="correo@ejemplo.com" required>
                </div>
                <div class="fila-formulario">
                    <div class="grupo-formulario">
                        <label>Contraseña *</label>
                        <input type="password" name="contrasena" placeholder="••••••••" required>
                    </div>
                    <div class="grupo-formulario">
                        <label>Teléfono</label>
                        <input type="tel" name="telefono" placeholder="+57 123 456 7890">
                    </div>
                </div>
            </div>
            <div class="modal-pie">
                <button type="button" class="btn btn-secundario" onclick="aplicacion.cerrarModal()">Cancelar</button>
                <button type="submit" class="btn btn-primario">Crear Usuario</button>
            </div>
        </form>
    `;
    this.abrirModal(contenido);
};

AplicacionSkyHelp.prototype.guardarNuevoUsuario = async function(evento) {
    evento.preventDefault();
    const datos = new FormData(evento.target);
    const rolNombre = datos.get('rol');

    try {
        // Resolver IdRol desde el nombre
        const roles = datosSkyHelp.roles.length ? datosSkyHelp.roles : await Api.getRoles();
        const rol = roles.find(r => normalizarTexto(r.nombreRol) === normalizarTexto(rolNombre));
        if (!rol) throw new Error('Rol no encontrado: ' + rolNombre);

        const nombre = datos.get('nombre');
        const rolNombreReal = rol.nombreRol;

        await Api.crearUsuario({
            nombreUsuarios: nombre.split(' ')[0],
            nombreCompleto: nombre,
            correo: datos.get('correo'),
            contrasena: datos.get('contrasena'),
            idRol: rol.idRol,
            estadoCuenta: 'Activo'
        });

        // Nota: si es técnico, el backend ya garantiza la fila en Tecnicos (CrearUsuario la crea
        // automáticamente cuando el rol asignado es Técnico) — no hace falta duplicarlo aquí.

        // Si es domiciliario, crear registro en tabla Domiciliarios
        if (normalizarTexto(rolNombreReal) === 'domiciliario') {
            const usuarios = await Api.getUsuarios();
            const nuevoUsuario = usuarios.find(u => u.correo === datos.get('correo'));
            if (nuevoUsuario) {
                await Api.crearDomiciliario({
                    nombreCompleto: nombre,
                    telefono: datos.get('telefono') || '',
                    email: datos.get('correo'),
                    estadoActividad: 'Activo',
                    IDUsuario: nuevoUsuario.idUsuario
                });
            }
        }

        this.cerrarModal();
        this.mostrarToast(`✅ Usuario ${nombre} creado exitosamente`);
        if (this.seccionActual === 'usuarios') this.cargarContenido('usuarios');
    } catch (e) {
        this.mostrarToast('Error al crear usuario: ' + e.message, 'error');
    }
};

AplicacionSkyHelp.prototype.confirmarEliminarUsuario = function(idUsuario) {
    const usuario = datosSkyHelp.usuarios.find(u => u.idUsuario === idUsuario);
    const nombre = escaparHtmlUsuarios(usuario ? (usuario.nombreCompleto || usuario.nombreUsuarios || usuario.correo) : '');
    const contenido = `
        <div class="modal-encabezado">
            <h3>Confirmar eliminación</h3>
            <button class="btn-cerrar-modal" onclick="aplicacion.cerrarModal()">✕</button>
        </div>
        <div class="modal-cuerpo" style="text-align:center;padding:2rem;">
            <p style="font-size:1.1rem;margin-bottom:1.5rem;">
                ¿Estás seguro de que deseas eliminar al usuario <strong>${nombre}</strong>?
            </p>
            <p style="color:var(--gris-500);font-size:0.9rem;">
                No podrá iniciar sesión, pero su historial se conserva.
                Puedes restaurarlo cuando quieras desde la pestaña “Eliminados”.
            </p>
        </div>
        <div class="modal-pie">
            <button class="btn btn-secundario" onclick="aplicacion.cerrarModal()">No</button>
            <button class="btn btn-primario" style="background:#ef4444;border-color:#ef4444;" onclick="aplicacion.eliminarUsuario('${idUsuario}')">Sí, eliminar</button>
        </div>
    `;
    this.abrirModal(contenido);
};

AplicacionSkyHelp.prototype.eliminarUsuario = async function(idUsuario) {
    try {
        await Api.eliminarUsuario(idUsuario);
        this.cerrarModal();
        this.mostrarToast('✅ Usuario eliminado correctamente');
        this.cargarContenido('usuarios');
    } catch (e) {
        this.cerrarModal();
        this.mostrarToast('Error al eliminar: ' + e.message, 'error');
    }
};

AplicacionSkyHelp.prototype.mostrarModalEditarUsuario = function(idUsuario) {
    const usuario = datosSkyHelp.usuarios.find(u => u.idUsuario === idUsuario);
    if (!usuario) return;

    const opcionesRoles = (datosSkyHelp.roles || []).map(r =>
        `<option value="${r.idRol}" ${r.idRol === usuario.idRol ? 'selected' : ''}>${r.nombreRol}</option>`
    ).join('');

    const contenido = `
        <div class="modal-encabezado">
            <h3>Editar Usuario</h3>
            <button class="btn-cerrar-modal" onclick="aplicacion.cerrarModal()">✕</button>
        </div>
        <form onsubmit="aplicacion.guardarEdicionUsuario(event, '${idUsuario}')">
            <div class="modal-cuerpo">
                <div class="fila-formulario">
                    <div class="grupo-formulario">
                        <label>Nombre Completo *</label>
                        <input type="text" name="nombreCompleto" value="${usuario.nombreCompleto || ''}" required>
                    </div>
                    <div class="grupo-formulario">
                        <label>Nombre Usuario *</label>
                        <input type="text" name="nombreUsuarios" value="${usuario.nombreUsuarios || ''}" required>
                    </div>
                </div>
                <div class="grupo-formulario">
                    <label>Correo *</label>
                    <input type="email" name="correo" value="${usuario.correo || ''}" required>
                </div>
                <div class="fila-formulario">
                    <div class="grupo-formulario">
                        <label>Rol *</label>
                        <select name="idRol" required>${opcionesRoles}</select>
                    </div>
                    <div class="grupo-formulario">
                        <label>Estado *</label>
                        <select name="estadoCuenta" required>
                            <option value="Activo" ${usuario.estadoCuenta === 'Activo' ? 'selected' : ''}>Activo</option>
                            <option value="Inactivo" ${usuario.estadoCuenta === 'Inactivo' ? 'selected' : ''}>Inactivo</option>
                        </select>
                    </div>
                </div>
                <div class="grupo-formulario">
                    <label>Nueva Contraseña <span style="color:var(--gris-500);font-size:0.85rem;">(dejar vacío para no cambiar)</span></label>
                    <input type="password" name="contrasena" placeholder="••••••••">
                </div>
            </div>
            <div class="modal-pie">
                <button type="button" class="btn btn-secundario" onclick="aplicacion.cerrarModal()">Cancelar</button>
                <button type="submit" class="btn btn-primario">Guardar Cambios</button>
            </div>
        </form>
    `;
    this.abrirModal(contenido);
};

AplicacionSkyHelp.prototype.guardarEdicionUsuario = async function(evento, idUsuario) {
    evento.preventDefault();
    const datos = new FormData(evento.target);

    try {
        const datosActualizar = {
            idUsuario:      idUsuario,
            nombreUsuarios: datos.get('nombreUsuarios'),
            nombreCompleto: datos.get('nombreCompleto'),
            correo:         datos.get('correo'),
            estadoCuenta:   datos.get('estadoCuenta'),
            telefono:       datosSkyHelp.usuarios.find(u => u.idUsuario === idUsuario)?.telefono || null, // conservar el teléfono
            idRol:          datos.get('idRol') // Incluir el rol
        };

        // Solo incluir contraseña si se proporciona
        const contrasena = datos.get('contrasena');
        if (contrasena) {
            datosActualizar.contrasena = contrasena;
        }

        await Api.actualizarUsuario(datosActualizar);

        this.cerrarModal();
        this.mostrarToast('✅ Usuario actualizado correctamente');
        this.cargarContenido('usuarios');
    } catch (e) {
        this.mostrarToast('Error al actualizar: ' + e.message, 'error');
    }
};


// Dirección de la API:
//  1. La que indique js/config.js (en Vercel: la URL de la API en Render).
//  2. Si no hay: el mismo origen de la página (local con dotnet run en 5191, Docker con nginx).
//  3. Con un servidor estático aparte (Live Server, http-server): el backend local.
const API_BASE = (window.SKYHELP_API_BASE || '').replace(/\/+$/, '')
    || ((location.protocol === 'file:' || ['5500', '5501', '27580', '3000'].includes(location.port))
        ? 'http://localhost:5191'
        : '');

const Api = {
    // Obtener token almacenado
    getToken() {
        return sessionStorage.getItem('skyhelp_token');
    },

    // Guardar sesión
    guardarSesion(token, rol, nombre, correo) {
        sessionStorage.setItem('skyhelp_token', token);
        sessionStorage.setItem('skyhelp_rol', rol);
        sessionStorage.setItem('skyhelp_nombre', nombre);
        sessionStorage.setItem('skyhelp_correo', correo);
    },

    // Limpiar sesión
    limpiarSesion() {
        sessionStorage.removeItem('skyhelp_token');
        sessionStorage.removeItem('skyhelp_rol');
        sessionStorage.removeItem('skyhelp_nombre');
        sessionStorage.removeItem('skyhelp_correo');
    },

    // Obtener usuario de sesión
    getUsuarioSesion() {
        const token = this.getToken();
        if (!token) return null;
        return {
            token,
            rol: sessionStorage.getItem('skyhelp_rol'),
            nombre: sessionStorage.getItem('skyhelp_nombre'),
            correo: sessionStorage.getItem('skyhelp_correo')
        };
    },

    // Headers con autorización
    headers() {
        return {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${this.getToken()}`
        };
    },

    // Convierte la respuesta de error del servidor en un mensaje legible. El servidor puede
    // devolver texto plano, un JSON propio ({ mensaje }) o un ProblemDetails de ASP.NET
    // ({ title, status, detail, errors }); nunca se muestra el JSON crudo al usuario.
    async mensajeError(respuesta, porDefecto) {
        let texto = '';
        try { texto = (await respuesta.text()).trim(); } catch { /* sin cuerpo */ }
        if (texto) {
            let datos = null;
            try { datos = JSON.parse(texto); } catch { /* no es JSON: texto plano */ }
            if (datos === null) return texto;
            if (typeof datos === 'string') return datos;
            if (datos.mensaje || datos.message) return datos.mensaje || datos.message;
            if (datos.errors && typeof datos.errors === 'object') {
                const primero = Object.values(datos.errors).flat()[0];
                if (primero) return primero;
            }
            if (datos.detail) return datos.detail;
        }
        const porEstado = {
            400: 'La solicitud no es válida. Revisa los datos e inténtalo de nuevo.',
            401: 'No autorizado. Verifica tus credenciales.',
            403: 'No tienes permiso para realizar esta acción.',
            404: 'No se encontró el recurso solicitado.',
            500: 'Ocurrió un error en el servidor. Inténtalo más tarde.'
        };
        return porDefecto || porEstado[respuesta.status] || `Error ${respuesta.status}`;
    },

    // Respuesta 429 (límite de solicitudes): arma un error con el tiempo de espera que indica
    // el servidor (cuerpo JSON o cabecera Retry-After). Devuelve null si no es un 429.
    async errorLimite(respuesta) {
        if (respuesta.status !== 429) return null;
        let datos = null;
        try { datos = JSON.parse(await respuesta.text()); } catch { /* sin cuerpo JSON */ }
        const segundos = datos?.reintentarEnSegundos || Number(respuesta.headers.get('Retry-After')) || 60;
        const error = new Error(datos?.mensaje || `Demasiadas solicitudes. Espera ${segundos} segundos e inténtalo de nuevo.`);
        error.status = 429;
        error.reintentarEnSegundos = segundos;
        return error;
    },

    // Petición genérica
    async request(method, endpoint, body = null) {
        const opciones = {
            method,
            headers: this.headers()
        };
        if (body) opciones.body = JSON.stringify(body);

        const respuesta = await fetch(`${API_BASE}${endpoint}`, opciones);

        if (respuesta.status === 401) {
            this.limpiarSesion();
            window.location.reload();
            return null;
        }

        const limite = await this.errorLimite(respuesta);
        if (limite) {
            if (typeof aplicacion !== 'undefined' && aplicacion?.mostrarToast) aplicacion.mostrarToast(limite.message, 'error');
            throw limite;
        }

        if (!respuesta.ok) {
            throw new Error(await this.mensajeError(respuesta));
        }

        const texto = await respuesta.text();
        if (!texto) return null;
        try { return JSON.parse(texto); } catch { return texto; }
    },

    get(endpoint)         { return this.request('GET', endpoint); },
    post(endpoint, body)  { return this.request('POST', endpoint, body); },
    put(endpoint, body)   { return this.request('PUT', endpoint, body); },
    delete(endpoint)      { return this.request('DELETE', endpoint); },

    // Petición binaria (descarga de archivos) — reutiliza los mismos headers/manejo de 401.
    async requestBlob(endpoint) {
        const respuesta = await fetch(`${API_BASE}${endpoint}`, { headers: this.headers() });

        if (respuesta.status === 401) {
            this.limpiarSesion();
            window.location.reload();
            return null;
        }
        if (!respuesta.ok) {
            throw new Error(await this.mensajeError(respuesta));
        }

        const disposicion = respuesta.headers.get('Content-Disposition') || '';
        const match = disposicion.match(/filename="?([^"]+)"?/);
        return { blob: await respuesta.blob(), nombreArchivo: match ? match[1] : 'descarga' };
    },

    // Auth
   async login(correo, contrasena) {
    const respuesta = await fetch(`${API_BASE}/api/Auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ correo, contrasena })
    });

    const limite = await this.errorLimite(respuesta);
    if (limite) throw limite;

    if (!respuesta.ok) {
        throw new Error(await this.mensajeError(respuesta,
            respuesta.status === 401 ? 'Correo o contraseña incorrectos.' : null));
    }

    return respuesta.json();
},

    logout() { return this.post('/api/Auth/logout'); },

    // ---- Restablecimiento de contrasena (publico, sin token) ----
    // Solicita el enlace temporal. El backend responde siempre lo mismo
    // exista o no la cuenta, para evitar enumeracion de usuarios.
    async solicitarRestablecimiento(correo) {
        let respuesta;
        try {
            respuesta = await fetch(`${API_BASE}/api/Auth/SolicitarRestablecimiento`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ correo })
            });
        } catch (e) {
            // "Failed to fetch" = no se pudo conectar con el backend.
            throw new Error('No se pudo conectar con el servidor. Verifica que el backend este en ejecucion en ' + API_BASE);
        }

        const limite = await this.errorLimite(respuesta);
        if (limite) throw limite;
        if (!respuesta.ok) throw new Error(await this.mensajeError(respuesta, 'No se pudo enviar el enlace de recuperación.'));
        const texto = await respuesta.text();
        return texto;
    },

    // Consume el token del enlace y define la nueva contrasena.
    async restablecerContrasena(token, nuevaContrasena) {
        let respuesta;
        try {
            respuesta = await fetch(`${API_BASE}/api/Auth/RestablecerContrasena`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ token, nuevaContrasena })
            });
        } catch (e) {
            throw new Error('No se pudo conectar con el servidor. Verifica que el backend este en ejecucion en ' + API_BASE);
        }

        const limite = await this.errorLimite(respuesta);
        if (limite) throw limite;
        if (!respuesta.ok) throw new Error(await this.mensajeError(respuesta, null));
        const texto = await respuesta.text();
        return texto;
    },
    // Roles
    getRoles()                    { return this.get('/api/rol/ObtenerRoles'); },

    // Tickets — el endpoint depende del rol
    getTickets() {
        const rol = sessionStorage.getItem('skyhelp_rol');
        if (rol === 'Administrador') return this.get('/api/tickets/ObtenerTickets');
        if (rol === 'Tecnico')       return this.get('/api/tickets/ObtenerTicketsAsignadosTecnico');
        return this.get('/api/tickets/ObtenerMisTickets');
    },
    crearTicket(ticket)           { return this.post('/api/tickets/CrearTicket', ticket); },
    actualizarTicket(ticket)      { return this.put('/api/tickets/ActualizarTicket', ticket); },
    actualizarEstadoTicket(idTicket, idEstado) { return this.put('/api/tickets/ActualizarEstadoTicket', { idTicket, idEstado }); },
    asignarTecnico(idTicket, idTecnico) { return this.put('/api/tickets/AsignarTecnico', { idTicket, idTecnico }); },
    iniciarDiagnostico(idTicket) { return this.put('/api/tickets/IniciarDiagnostico', { idTicket }); },
    registrarDiagnostico(idTicket, datos) { return this.put('/api/tickets/RegistrarDiagnostico', { idTicket, ...datos }); },
    actualizarDetallesTicket(idTicket, categoria, prioridad, descripcion) {
        return this.put('/api/tickets/ActualizarDetallesTicket', { idTicket, categoria, prioridad, descripcion });
    },

    // Progreso del servicio (diagnóstico/reparación)
    obtenerProgresoTicket(idTicket) { return this.get(`/api/tickets/ObtenerProgreso?idTicket=${idTicket}`); },
    actualizarProgresoTicket(idTicket, porcentaje, etapa, descripcion) {
        return this.put('/api/tickets/ActualizarProgreso', { idTicket, porcentaje, etapa, descripcion });
    },
    finalizarDiagnostico(idTicket, datos) { return this.put('/api/tickets/FinalizarDiagnostico', { idTicket, ...datos }); },

    // Usuarios
    getUsuarios()                 { return this.get('/api/usuarios/ObtenerUsuarios'); },
    // A diferencia de getUsuarios (solo admin), cualquier rol autenticado puede llamar esta —
    // la necesitan técnico/domiciliario para resolver el nombre del cliente en sus tickets.
    getNombresUsuarios()          { return this.get('/api/usuarios/ObtenerNombres'); },
    crearUsuario(usuario)         { return this.post('/api/usuarios/CrearUsuario', usuario); },
    actualizarUsuario(usuario)    { return this.put('/api/usuarios/ActualizarUsuario', usuario); },
    eliminarUsuario(id)           { return this.delete(`/api/usuarios/EliminarUsuario?id=${id}`); },
    getUsuariosEliminados()       { return this.get('/api/usuarios/ObtenerUsuariosEliminados'); },
    restaurarUsuarios(ids)        { return this.post('/api/usuarios/RestaurarUsuarios', { ids }); },

    // Estados de tickets
    getEstadosTickets()           { return this.get('/api/estadostickets/ObtenerEstadosTickets'); },

    // Técnicos
    getTecnicos()                 { return this.get('/api/tecnicos/ObtenerTecnicos'); },

    // Domiciliarios
    getDomiciliarios()            { return this.get('/api/domiciliarios/ObtenerDomiciliarios'); },
    getDomiciliarioActual()       { return this.get('/api/domiciliarios/ObtenerDomiciliarioActual'); },

    // Pedidos
    confirmarEntrega(idTicket)    { return this.post('/api/pedidos/ConfirmarEntrega', { idTicket }); },
    asignarDomiciliario(idTicket, idDomiciliario) { return this.post('/api/pedidos/AsignarDomiciliario', { idTicket, idDomiciliario }); },
    getMisEntregas()               { return this.get('/api/pedidos/MisEntregas'); },
    getPedidos()                   { return this.get('/api/pedidos/ObtenerPedidos'); },

    // Cambios de perfil
    cambiarNombre(data)           { return this.put('/api/usuarios/CambiarNombre', data); },
    cambiarCorreo(data)           { return this.put('/api/usuarios/CambiarCorreo', data); },
    cambiarContrasena(data)       { return this.put('/api/usuarios/CambiarContrasena', data); },

    // Auditorías
    getAuditorias(filtros = {}) {
        const params = new URLSearchParams();
        if (filtros.usuario) params.set('usuario', filtros.usuario);
        if (filtros.accion)  params.set('accion', filtros.accion);
        if (filtros.modulo)  params.set('modulo', filtros.modulo);
        if (filtros.desde)   params.set('desde', filtros.desde);
        if (filtros.hasta)   params.set('hasta', filtros.hasta);
        const query = params.toString();
        return this.get(`/api/auditorias/ObtenerAuditorias${query ? `?${query}` : ''}`);
    },
    // Logs del sistema (solo administrador; paginados en el servidor)
    getLogs(filtros = {}) {
        const params = new URLSearchParams();
        Object.entries(filtros).forEach(([clave, valor]) => {
            if (valor !== undefined && valor !== null && valor !== '') params.set(clave, valor);
        });
        return this.get(`/api/Logs/ObtenerLogs?${params.toString()}`);
    },
    getResumenLogs() { return this.get('/api/Logs/Resumen'); },
    // Reportes
    generarReporte(request)       { return this.post('/api/reportes/GenerarReporte', request); },
    getReportesRecientes()        { return this.get('/api/reportes/ObtenerReportesRecientes'); },
    exportarReporte(idReporte, formato) {
        const rutas = { csv: 'ExportarCsv', excel: 'ExportarExcel', pdf: 'ExportarPdf' };
        return this.requestBlob(`/api/reportes/${rutas[formato]}/${idReporte}`);
    },

    // Asistente Sky (RAG). No usa request(): ante un 401 aquella recarga la página de inmediato,
    // y el chat necesita el código de estado para mostrar su propio aviso antes de cerrar sesión.
    // Los errores llegan como texto plano; el Error lleva el código en error.status.
    async preguntarSky(pregunta) {
        const respuesta = await fetch(`${API_BASE}/api/Rag/preguntar`, {
            method: 'POST',
            headers: this.headers(),
            body: JSON.stringify({ pregunta })
        });
        if (!respuesta.ok) {
            const error = new Error(await this.mensajeError(respuesta));
            error.status = respuesta.status;
            throw error;
        }
        return respuesta.json();
    },

    // Estadísticas
    getResumenEstadisticas(desde, hasta) {
        const params = new URLSearchParams();
        if (desde) params.set('desde', desde);
        if (hasta) params.set('hasta', hasta);
        const query = params.toString();
        return this.get(`/api/estadisticas/ResumenEstadisticas${query ? `?${query}` : ''}`);
    },
};

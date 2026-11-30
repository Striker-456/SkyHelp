
const API_BASE = 'http://localhost:5191';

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

        if (!respuesta.ok) {
            const error = await respuesta.text();
            throw new Error(error || `Error ${respuesta.status}`);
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
            const error = await respuesta.text();
            throw new Error(error || `Error ${respuesta.status}`);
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

    if (!respuesta.ok) {
        const error = await respuesta.text();
        throw new Error(error || 'Credenciales inválidas');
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

        const texto = await respuesta.text();
        if (respuesta.status === 429)
            throw new Error('Demasiadas solicitudes. Espera un minuto antes de intentar de nuevo.');
        if (!respuesta.ok) throw new Error(texto || 'No se pudo enviar el enlace de recuperacion');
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

        const texto = await respuesta.text();
        if (respuesta.status === 429)
            throw new Error('Demasiadas solicitudes. Espera un minuto antes de intentar de nuevo.');
        if (!respuesta.ok) throw new Error(texto || 'No se pudo restablecer la contrasena');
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
    getTicketsPorDomiciliario(idDomiciliario) { return this.get(`/api/tickets/ObtenerTicketsAsignadosDomiciliario?idDomiciliario=${idDomiciliario}`); },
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
    getNombreUsuarioPorId(id)     { return this.get(`/api/usuarios/ObtenerNombrePorId?id=${id}`); },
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
    crearDomiciliario(domiciliario) { return this.post('/api/domiciliarios/CrearDomiciliario', domiciliario); },

    // Pedidos
    getPedidosAsignadosDomi()     { return this.get('/api/pedidos/ObtenerPedidosAsignadosDomi'); },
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
    getAuditoriaPorId(id) { return this.get(`/api/auditorias/ObtenerAuditoriaPorID?id=${id}`); },

    // Reportes
    generarReporte(request)       { return this.post('/api/reportes/GenerarReporte', request); },
    getReportesRecientes()        { return this.get('/api/reportes/ObtenerReportesRecientes'); },
    exportarReporte(idReporte, formato) {
        const rutas = { csv: 'ExportarCsv', excel: 'ExportarExcel', pdf: 'ExportarPdf' };
        return this.requestBlob(`/api/reportes/${rutas[formato]}/${idReporte}`);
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

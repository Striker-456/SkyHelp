// js/modules/navigation.js
// Métodos de navegación y barra lateral

AplicacionSkyHelp.prototype.inicializarBarraLateral = function() {
    if (!this.usuarioActual) return;
    
    const itemsNav = this.obtenerItemsNavPorRol(this.usuarioActual.rol);
    const navegacionBarra = document.getElementById('navegacion-barra');
    
    navegacionBarra.innerHTML = itemsNav.map(item => `
        <a class="item-nav ${item.id === 'dashboard' ? 'activo' : ''}" onclick="aplicacion.navegarA('${item.id}')" data-seccion="${item.id}">
            ${item.icono}
            <span>${item.etiqueta}</span>
        </a>
    `).join('');
    
    // Actualizar información del usuario
    document.getElementById('nombre-usuario').textContent = this.usuarioActual.nombre;
    document.getElementById('rol-usuario').textContent = this.usuarioActual.rol;
    document.getElementById('avatar-usuario').textContent = this.usuarioActual.nombre.charAt(0);
};

AplicacionSkyHelp.prototype.obtenerItemsNavPorRol = function(rol) {
    const itemsComunes = [
        {
            id: 'dashboard',
            etiqueta: 'Dashboard',
            icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect width="7" height="9" x="3" y="3" rx="1"/><rect width="7" height="5" x="14" y="3" rx="1"/><rect width="7" height="9" x="14" y="12" rx="1"/><rect width="7" height="5" x="3" y="16" rx="1"/></svg>'
        },
        {
            id: 'tickets',
            etiqueta: 'Tickets',
            icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z"/></svg>'
        }
    ];
    
    if (rol === 'administrador') {
        return [
            ...itemsComunes,
            {
                id: 'tecnicos',
                etiqueta: 'Técnicos',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg>'
            },
            {
                id: 'domiciliarios',
                etiqueta: 'Domiciliarios',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect width="16" height="13" x="6" y="4" rx="2"/><path d="M22 7h-2M7 7H1M7 20H4a1 1 0 0 1-1-1v-2a1 1 0 0 1 1-1h3m13 0h-3m-10 0h7M14 16a2 2 0 1 1-4 0 2 2 0 0 1 4 0Z"/></svg>'
            },
            {
                id: 'usuarios',
                etiqueta: 'Usuarios',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg>'
            },
            {
                id: 'auditoria',
                etiqueta: 'Auditorías',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M9 11l3 3L22 4"/><path d="M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11"/></svg>'
            },
            {
                id: 'reportes',
                etiqueta: 'Reportes',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/><line x1="16" y1="17" x2="8" y2="17"/></svg>'
            },
            {
                id: 'estadisticas',
                etiqueta: 'Estadísticas',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M3 3v18h18"/><path d="m19 9-5 5-4-4-3 3"/></svg>'
            },
            {
                id: 'logs',
                etiqueta: 'Logs',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><polyline points="4 17 10 11 4 5"/><line x1="12" y1="19" x2="20" y2="19"/></svg>'
            },
            {
                id: 'configuracion',
                etiqueta: 'Configuración',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M12.22 2h-.44a2 2 0 0 0-2 2v.18a2 2 0 0 1-1 1.73l-.43.25a2 2 0 0 1-2 0l-.15-.08a2 2 0 0 0-2.73.73l-.22.38a2 2 0 0 0 .73 2.73l.15.1a2 2 0 0 1 1 1.72v.51a2 2 0 0 1-1 1.74l-.15.09a2 2 0 0 0-.73 2.73l.22.38a2 2 0 0 0 2.73.73l.15-.08a2 2 0 0 1 2 0l.43.25a2 2 0 0 1 1 1.73V20a2 2 0 0 0 2 2h.44a2 2 0 0 0 2-2v-.18a2 2 0 0 1 1-1.73l.43-.25a2 2 0 0 1 2 0l.15.08a2 2 0 0 0 2.73-.73l.22-.39a2 2 0 0 0-.73-2.73l-.15-.08a2 2 0 0 1-1-1.74v-.5a2 2 0 0 1 1-1.74l.15-.09a2 2 0 0 0 .73-2.73l-.22-.38a2 2 0 0 0-2.73-.73l-.15.08a2 2 0 0 1-2 0l-.43-.25a2 2 0 0 1-1-1.73V4a2 2 0 0 0-2-2z"/><circle cx="12" cy="12" r="3"/></svg>'
            }
        ];
    } else if (rol === 'tecnico') {
        return [
            ...itemsComunes,
            {
                id: 'perfil',
                etiqueta: 'Mi Perfil',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/></svg>'
            }
        ];
    } else if (rol === 'domiciliario') {
        return [
            {
                id: 'dashboard',
                etiqueta: 'Mis Entregas',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect width="16" height="13" x="6" y="4" rx="2"/><path d="M22 7h-2M7 7H1M7 20H4a1 1 0 0 1-1-1v-2a1 1 0 0 1 1-1h3m13 0h-3m-10 0h7M14 16a2 2 0 1 1-4 0 2 2 0 0 1 4 0Z"/></svg>'
            },
            {
                id: 'historial',
                etiqueta: 'Historial',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8"/><path d="M3 3v5h5"/><path d="M12 7v5l4 2"/></svg>'
            },
            {
                id: 'perfil',
                etiqueta: 'Mi Perfil',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/></svg>'
            }
        ];
    } else {
        return [
            ...itemsComunes,
            {
                id: 'perfil',
                etiqueta: 'Mi Perfil',
                icono: '<svg class="icono" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/></svg>'
            }
        ];
    }
};

AplicacionSkyHelp.prototype.alternarBarraLateral = function() {
    const barraLateral = document.getElementById('barra-lateral');
    if (!barraLateral) return;
    
    // Toggle la clase minimizada
    if (barraLateral.classList.contains('minimizada')) {
        barraLateral.classList.remove('minimizada');
        this.barraLateralAbierta = true;
    } else {
        barraLateral.classList.add('minimizada');
        this.barraLateralAbierta = false;
    }
};

AplicacionSkyHelp.prototype.navegarA = function(seccion) {
    this.seccionActual = seccion;

    // Registrar en historial del navegador para que la flecha atrás funcione
    history.pushState({ seccion }, '', `#${seccion}`);
    
    // Actualizar elemento de navegación activo
    const itemsNav = document.querySelectorAll('.item-nav');
    itemsNav.forEach(item => {
        if (item.dataset.seccion === seccion) {
            item.classList.add('activo');
        } else {
            item.classList.remove('activo');
        }
    });
    
    // Actualizar título de página
    const titulos = {
        dashboard: 'Dashboard',
        tickets: 'Gestión de Tickets',
        tecnicos: 'Gestión de Técnicos',
        domiciliarios: 'Gestión de Domiciliarios',
        usuarios: 'Gestión de Usuarios',
        auditoria: 'Auditorías',
        reportes: 'Reportes',
        estadisticas: 'Estadísticas',
        logs: 'Logs del Sistema',
        configuracion: 'Configuración',
        perfil: 'Mi Perfil',
        historial: 'Historial de Entregas'
    };
    document.getElementById('titulo-pagina').textContent = titulos[seccion] || 'Dashboard';
    
    // Cargar contenido
    this.cargarContenido(seccion);
};

AplicacionSkyHelp.prototype.cargarContenido = async function(seccion) {
    const areaContenido = document.getElementById('area-contenido');
    areaContenido.innerHTML = '<div style="padding:2rem;text-align:center;">Cargando...</div>';

    let contenido = '';
    switch (seccion) {
        case 'dashboard':
            contenido = await this.obtenerContenidoDashboard();
            break;
        case 'tickets':
            contenido = await this.obtenerContenidoTickets();
            break;
        case 'tecnicos':
            contenido = await this.obtenerContenidoTechnicos();
            break;
        case 'domiciliarios':
            contenido = await this.obtenerContenidoDomiciliarios();
            break;
        case 'usuarios':
            contenido = await this.obtenerContenidoUsuarios();
            break;
        case 'auditoria':
            contenido = await this.obtenerContenidoAuditoria();
            break;
        case 'reportes':
            contenido = await this.obtenerContenidoReportes();
            break;
        case 'estadisticas':
            contenido = await this.obtenerContenidoEstadisticas();
            break;
        case 'logs':
            contenido = await this.obtenerContenidoLogs();
            break;
        case 'configuracion':
            contenido = this.obtenerContenidoConfiguracion();
            break;
        case 'perfil':
            contenido = await this.obtenerContenidoPerfil();
            break;
        case 'historial':
            contenido = await this.obtenerContenidoHistorial();
            break;
    }

    areaContenido.innerHTML = contenido;

    if (seccion === 'tickets') this.inicializarFiltrosTickets();
};

// js/modules/domiciliarios.js
// Módulo de administración de Domiciliarios: asignación de pedidos (solo tras diagnóstico
// del técnico) y vista general de domiciliarios con su carga de entregas.

AplicacionSkyHelp.prototype.obtenerContenidoDomiciliarios = async function() {
    let tickets = [];
    let estados = [];
    let tecnicos = [];
    let usuarios = [];
    let domiciliarios = [];
    let pedidos = [];

    try {
        const resultados = await Promise.allSettled([
            Api.getTickets(),
            Api.getEstadosTickets(),
            Api.getTecnicos(),
            Api.getUsuarios(),
            Api.getDomiciliarios(),
            Api.getPedidos()
        ]);
        tickets       = resultados[0].status === 'fulfilled' ? (resultados[0].value || []) : [];
        estados       = resultados[1].status === 'fulfilled' ? (resultados[1].value || []) : [];
        tecnicos      = resultados[2].status === 'fulfilled' ? (resultados[2].value || []) : [];
        usuarios      = resultados[3].status === 'fulfilled' ? (resultados[3].value || []) : [];
        domiciliarios = resultados[4].status === 'fulfilled' ? (resultados[4].value || []) : [];
        pedidos       = resultados[5].status === 'fulfilled' ? (resultados[5].value || []) : [];
    } catch (e) {
        this.mostrarToast('Error al cargar domiciliarios: ' + e.message, 'error');
    }

    datosSkyHelp.domiciliarios = domiciliarios;

    const getEstadoNombre = (idEstado) => {
        const e = estados.find(e => e.idEstado === idEstado);
        return e ? e.nombreEstado : '';
    };

    const getNombreUsuario = (idUsuario) => {
        const u = usuarios.find(u => u.idUsuario === idUsuario);
        return u ? (u.nombreCompleto || u.NombreCompleto || u.nombreUsuarios || u.NombreUsuarios || u.correo) : '—';
    };

    const getNombreTecnico = (idTecnico) => {
        if (!idTecnico) return 'Sin asignar';
        const t = tecnicos.find(t => t.idTecnico === idTecnico);
        return t ? (t.nombreCompleto || getNombreUsuario(t.idUsuario)) : 'Sin asignar';
    };

    // Listos para asignar: el técnico ya diagnosticó, todavía no tienen domiciliario, y el ticket
    // no está resuelto/cerrado.
    this._asignacionCache = tickets
        .filter(t => t.diagnostico && !t.idDomiciliario && !getEstadoNombre(t.idEstado).toLowerCase().includes('resuel'))
        .map(t => ({ ...t, nombreCliente: getNombreUsuario(t.idUsuario), nombreTecnico: getNombreTecnico(t.idTecnico) }));

    // Solo los domiciliarios activos pueden recibir entregas nuevas.
    const disponibles = domiciliarios.filter(d => (d.estadoActividad || 'Activo').toLowerCase() === 'activo');
    this._opcionesDomiciliarios = disponibles.map(d =>
        `<option value="${d.idDomiciliario}">${escaparHtmlUsuarios(d.nombreCompleto || d.email || '')}</option>`).join('');
    this._hayDomiciliariosDisponibles = disponibles.length > 0;

    // Carga de entregas de cada domiciliario (para la tabla y sus filtros).
    this._domiciliariosCache = domiciliarios.map(d => {
        const pedidosDomi = pedidos.filter(p => p.idDomiciliario === d.idDomiciliario);
        return {
            ...d,
            entregasActivas: pedidosDomi.filter(p => p.estadoPedido !== 'Entregado').length,
            entregasRealizadas: pedidosDomi.filter(p => p.estadoPedido === 'Entregado').length
        };
    }).sort((a, b) => (a.nombreCompleto || '').localeCompare(b.nombreCompleto || '', 'es'));

    this.reiniciarPaginacion('asignacion', () => this.filtrarAsignaciones());
    this.reiniciarPaginacion('domiciliarios', () => this.filtrarDomiciliarios());
    const pagAsignacion = this.paginar('asignacion', this._asignacionCache);
    const pagDomiciliarios = this.paginar('domiciliarios', this._domiciliariosCache);

    return `
        <div class="deslizar-arriba">
            <div class="encabezado-tickets">
                <h3>Gestión de Domiciliarios</h3>
            </div>
            <div class="tarjeta">
                <div class="barra-filtros filtros">
                    <input type="text" id="busqueda-domiciliarios" class="entrada-busqueda" placeholder="Buscar por nombre, teléfono o correo..."
                        oninput="aplicacion.irAPagina('domiciliarios', 1)">
                    <select id="filtro-estado-domiciliarios" onchange="aplicacion.irAPagina('domiciliarios', 1)">
                        <option value="todos">Todos los estados</option>
                        <option value="activo">Activos</option>
                        <option value="inactivo">Inactivos</option>
                    </select>
                    <select id="filtro-carga-domiciliarios" onchange="aplicacion.irAPagina('domiciliarios', 1)">
                        <option value="todos">Cualquier carga</option>
                        <option value="con-activas">Con entregas en curso</option>
                        <option value="sin-activas">Sin entregas en curso</option>
                    </select>
                    <select id="orden-domiciliarios" onchange="aplicacion.irAPagina('domiciliarios', 1)">
                        <option value="nombre">Nombre (A–Z)</option>
                        <option value="mas-entregas">Más entregas realizadas</option>
                        <option value="mas-activas">Más entregas en curso</option>
                    </select>
                    <button class="btn btn-secundario btn-limpiar-filtros" onclick="aplicacion.limpiarFiltrosDomiciliarios()">Limpiar</button>
                </div>
                <div class="contenedor-tabla">
                    <table>
                        <thead>
                            <tr>
                                <th>Domiciliario</th>
                                <th>Estado</th>
                                <th>Teléfono</th>
                                <th>Entregas</th>
                            </tr>
                        </thead>
                        <tbody id="cuerpo-tabla-domiciliarios">${this.renderizarFilasDomiciliarios(pagDomiciliarios.items)}</tbody>
                    </table>
                </div>
                <div id="paginador-domiciliarios">${this.renderizarPaginador('domiciliarios', pagDomiciliarios)}</div>
            </div>

            <div class="encabezado-tickets" style="margin-top:2rem;">
                <h3>Diagnósticos listos para asignar</h3>
            </div>
            <div class="tarjeta">
                <div class="contenedor-tabla">
                    <table>
                        <thead>
                            <tr>
                                <th>Ticket</th>
                                <th>Cliente</th>
                                <th>Equipo</th>
                                <th>Técnico</th>
                                <th>Diagnóstico</th>
                                <th>Asignar Domiciliario</th>
                            </tr>
                        </thead>
                        <tbody id="cuerpo-tabla-asignacion">${this.renderizarFilasAsignacion(pagAsignacion.items)}</tbody>
                    </table>
                </div>
                <div id="paginador-asignacion">${this.renderizarPaginador('asignacion', pagAsignacion)}</div>
            </div>
        </div>
    `;
};

AplicacionSkyHelp.prototype.renderizarFilasAsignacion = function(lista) {
    if (!lista || lista.length === 0) {
        return `<tr><td colspan="6" class="sin-resultados">No hay diagnósticos pendientes de asignar</td></tr>`;
    }
    const deshabilitado = this._hayDomiciliariosDisponibles ? '' : 'disabled';
    return lista.map(t => {
        const id = t.idTicket;
        const numero = t.numeroTicket ? `#${t.numeroTicket}` : id.substring(0, 8) + '...';
        return `
            <tr>
                <td><strong>${numero}</strong></td>
                <td>${escaparHtmlUsuarios(t.nombreCliente)}</td>
                <td>${escaparHtmlUsuarios(t.categoria || '')}</td>
                <td>${escaparHtmlUsuarios(t.nombreTecnico)}</td>
                <td style="max-width:260px;">${escaparHtmlUsuarios(t.diagnostico || '')}</td>
                <td>
                    <div class="acciones-ticket">
                        <select id="sel-domi-${id}" ${deshabilitado}>${this._opcionesDomiciliarios || ''}</select>
                        <button class="btn btn-primario" style="padding:0.5rem 1rem;font-size:0.8125rem;"
                            onclick="aplicacion.asignarDomiciliarioATicket('${id}')" ${deshabilitado}>Asignar</button>
                    </div>
                </td>
            </tr>`;
    }).join('');
};

AplicacionSkyHelp.prototype.filtrarAsignaciones = function() {
    const pag = this.paginar('asignacion', this._asignacionCache || []);
    const cuerpo = document.getElementById('cuerpo-tabla-asignacion');
    if (cuerpo) cuerpo.innerHTML = this.renderizarFilasAsignacion(pag.items);
    const paginador = document.getElementById('paginador-asignacion');
    if (paginador) paginador.innerHTML = this.renderizarPaginador('asignacion', pag);
};

AplicacionSkyHelp.prototype.renderizarFilasDomiciliarios = function(lista) {
    if (!lista || lista.length === 0) {
        const hay = (this._domiciliariosCache || []).length > 0;
        return `<tr><td colspan="4" class="sin-resultados">${hay ? 'Ningún domiciliario coincide con los filtros' : 'No hay domiciliarios registrados'}</td></tr>`;
    }
    return lista.map(d => {
        const activo = (d.estadoActividad || 'Activo').toLowerCase() === 'activo';
        const nombre = d.nombreCompleto || d.email || '';
        // Misma estructura visual que la tabla de Técnicos (avatar + nombre + correo).
        return `
            <tr>
                <td>
                    <div class="info-tecnico">
                        <div class="avatar-tecnico">${escaparHtmlUsuarios((nombre || '?').charAt(0))}</div>
                        <div class="datos-tecnico">
                            <div class="nombre-tecnico">${escaparHtmlUsuarios(nombre)}</div>
                            <div class="email-tecnico">${escaparHtmlUsuarios(d.email || '')}</div>
                        </div>
                    </div>
                </td>
                <td><span class="insignia-estado ${activo ? 'insignia-verde' : 'insignia-rojo'}">${activo ? 'Activo' : 'Inactivo'}</span></td>
                <td>${escaparHtmlUsuarios(d.telefono || '—')}</td>
                <td>${d.entregasActivas} en curso · ${d.entregasRealizadas} entregadas</td>
            </tr>`;
    }).join('');
};

AplicacionSkyHelp.prototype.filtrarDomiciliarios = function() {
    const termino = normalizarBusqueda(document.getElementById('busqueda-domiciliarios')?.value.trim() || '');
    const estado = document.getElementById('filtro-estado-domiciliarios')?.value || 'todos';
    const carga = document.getElementById('filtro-carga-domiciliarios')?.value || 'todos';
    const orden = document.getElementById('orden-domiciliarios')?.value || 'nombre';

    const filtrados = (this._domiciliariosCache || []).filter(d =>
        (termino === '' || normalizarBusqueda(`${d.nombreCompleto} ${d.telefono} ${d.email}`).includes(termino)) &&
        (estado === 'todos' || (d.estadoActividad || 'Activo').toLowerCase() === estado) &&
        (carga === 'todos' || (carga === 'con-activas' ? d.entregasActivas > 0 : d.entregasActivas === 0)));

    if (orden === 'mas-entregas') filtrados.sort((a, b) => b.entregasRealizadas - a.entregasRealizadas);
    else if (orden === 'mas-activas') filtrados.sort((a, b) => b.entregasActivas - a.entregasActivas);
    else filtrados.sort((a, b) => (a.nombreCompleto || '').localeCompare(b.nombreCompleto || '', 'es'));

    const pag = this.paginar('domiciliarios', filtrados);
    const cuerpo = document.getElementById('cuerpo-tabla-domiciliarios');
    if (cuerpo) cuerpo.innerHTML = this.renderizarFilasDomiciliarios(pag.items);
    const paginador = document.getElementById('paginador-domiciliarios');
    if (paginador) paginador.innerHTML = this.renderizarPaginador('domiciliarios', pag);
};

AplicacionSkyHelp.prototype.limpiarFiltrosDomiciliarios = function() {
    const valores = {
        'busqueda-domiciliarios': '', 'filtro-estado-domiciliarios': 'todos',
        'filtro-carga-domiciliarios': 'todos', 'orden-domiciliarios': 'nombre'
    };
    Object.entries(valores).forEach(([id, v]) => { const el = document.getElementById(id); if (el) el.value = v; });
    this.irAPagina('domiciliarios', 1);
};

AplicacionSkyHelp.prototype.asignarDomiciliarioATicket = async function(idTicket) {
    const select = document.getElementById(`sel-domi-${idTicket}`);
    const idDomiciliario = select ? select.value : null;
    if (!idDomiciliario) {
        this.mostrarToast('Selecciona un domiciliario', 'advertencia');
        return;
    }

    try {
        await Api.asignarDomiciliario(idTicket, idDomiciliario);
        this.mostrarToast('✅ Domiciliario asignado exitosamente');
        if (this.seccionActual === 'domiciliarios') this.cargarContenido('domiciliarios');
    } catch (e) {
        this.mostrarToast('Error al asignar el domiciliario: ' + e.message, 'error');
    }
};

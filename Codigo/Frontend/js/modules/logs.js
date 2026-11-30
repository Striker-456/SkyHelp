// js/modules/logs.js
// Logs técnicos del sistema (solo administrador): peticiones a la API, advertencias y errores.
// A diferencia de Auditorías (acciones de los usuarios), aquí se ve qué pasó en el servidor.
// La tabla puede crecer mucho, así que filtros y paginación se resuelven en el servidor.

const CLASE_NIVEL_LOG = {
    'Información': 'insignia-azul',
    'Advertencia': 'insignia-amarillo',
    'Error': 'insignia-rojo',
    'Crítico': 'insignia-rojo'
};

const formatearFechaLog = (fecha) => {
    const d = new Date(fecha);
    if (isNaN(d)) return { dia: '', hora: '' };
    return {
        dia: d.toLocaleDateString('es-CO', { day: '2-digit', month: '2-digit', year: 'numeric' }),
        hora: d.toLocaleTimeString('es-CO', { hour: '2-digit', minute: '2-digit', second: '2-digit' })
    };
};

AplicacionSkyHelp.prototype.obtenerContenidoLogs = async function() {
    this.reiniciarPaginacion('logs', () => this._logsCargar());

    let resumen = { porNivel: [], peticionesLentas: 0 };
    try { resumen = await Api.getResumenLogs() || resumen; } catch (e) { /* el resumen es opcional */ }
    const conteo = (nivel) => (resumen.porNivel || []).find(n => n.nivel === nivel)?.total || 0;

    const tarjeta = (titulo, valor, color, icono) => `
        <div class="tarjeta logs-resumen-tarjeta">
            <div class="logs-resumen-icono" style="background:${color};">${icono}</div>
            <div>
                <div class="logs-resumen-titulo">${titulo}</div>
                <div class="logs-resumen-valor">${Number(valor).toLocaleString('es-CO')}</div>
            </div>
        </div>`;

    const html = `
    <div class="deslizar-arriba" style="display:flex;flex-direction:column;gap:1.5rem;">
        <div class="tarjeta" style="padding:1.5rem 1.75rem;background:linear-gradient(135deg,var(--color-primario) 0%,var(--color-rosa) 100%);">
            <h2 style="color:white;margin:0 0 0.25rem;">Logs del Sistema</h2>
            <p style="color:rgba(255,255,255,0.85);margin:0;font-size:0.9375rem;">
                Registro técnico del servidor: cada petición a la API con su resultado y duración, advertencias y errores.
                Se conservan 30 días.
            </p>
        </div>

        <div class="logs-resumen">
            ${tarjeta('Información (24 h)', conteo('Información'), '#3b82f6', 'i')}
            ${tarjeta('Advertencias (24 h)', conteo('Advertencia'), '#f59e0b', '!')}
            ${tarjeta('Errores (24 h)', conteo('Error') + conteo('Crítico'), '#ef4444', '✕')}
            ${tarjeta('Peticiones lentas (24 h)', resumen.peticionesLentas || 0, '#8b5cf6', '⏱')}
        </div>

        <div class="tarjeta" style="padding:1.25rem 1.75rem;">
            <div class="barra-filtros filtros" style="margin-bottom:0;">
                <input type="text" id="logs-texto" class="entrada-busqueda" placeholder="Buscar en mensaje, usuario, IP u origen..."
                    onkeydown="if(event.key==='Enter') aplicacion.irAPagina('logs', 1)" onchange="aplicacion.irAPagina('logs', 1)">
                <select id="logs-nivel" onchange="aplicacion.irAPagina('logs', 1)">
                    <option value="">Todos los niveles</option>
                    <option>Información</option><option>Advertencia</option><option>Error</option><option>Crítico</option>
                </select>
                <select id="logs-tipo" onchange="aplicacion.irAPagina('logs', 1)">
                    <option value="">Todo</option>
                    <option value="peticiones">Peticiones a la API</option>
                    <option value="sistema">Eventos del sistema</option>
                </select>
                <input type="date" id="logs-desde" title="Desde" onchange="aplicacion.irAPagina('logs', 1)">
                <input type="date" id="logs-hasta" title="Hasta" onchange="aplicacion.irAPagina('logs', 1)">
                <button class="btn btn-secundario btn-limpiar-filtros" onclick="aplicacion._logsLimpiar()">Limpiar</button>
                <button class="btn btn-primario btn-limpiar-filtros" onclick="aplicacion.irAPagina('logs', aplicacion._estadoPaginacion('logs').pagina)">Actualizar</button>
            </div>
        </div>

        <div class="tarjeta" style="padding:1.75rem;">
            <div class="contenedor-tabla">
                <table class="tabla-logs">
                    <thead>
                        <tr><th>Fecha / Hora</th><th>Nivel</th><th>Mensaje</th><th>Usuario</th><th>Dirección IP</th><th>Origen</th><th></th></tr>
                    </thead>
                    <tbody id="logs-tbody"><tr><td colspan="7" class="sin-resultados">Cargando...</td></tr></tbody>
                </table>
            </div>
            <div id="paginador-logs"></div>
        </div>
    </div>`;

    // La tabla se llena después de insertar el HTML (necesita los filtros en el DOM).
    setTimeout(() => this._logsCargar(), 0);
    return html;
};

AplicacionSkyHelp.prototype._logsCargar = async function() {
    const cuerpo = document.getElementById('logs-tbody');
    if (!cuerpo) return;
    const estado = this._estadoPaginacion('logs');
    const filtros = {
        texto: document.getElementById('logs-texto')?.value.trim() || '',
        nivel: document.getElementById('logs-nivel')?.value || '',
        tipo: document.getElementById('logs-tipo')?.value || '',
        desde: document.getElementById('logs-desde')?.value || '',
        hasta: document.getElementById('logs-hasta')?.value || '',
        pagina: estado.pagina,
        tamano: estado.porPagina
    };

    let respuesta = { total: 0, items: [] };
    try {
        respuesta = await Api.getLogs(filtros) || respuesta;
    } catch (e) {
        cuerpo.innerHTML = `<tr><td colspan="7" class="sin-resultados">No se pudieron cargar los logs: ${escaparHtmlUsuarios(e.message)}</td></tr>`;
        return;
    }

    this._logsCache = respuesta.items || [];
    const total = respuesta.total || 0;
    const totalPaginas = Math.max(1, Math.ceil(total / estado.porPagina));
    // Si los filtros dejaron menos páginas que la actual, volver a la última disponible.
    if (estado.pagina > totalPaginas && total > 0) {
        estado.pagina = totalPaginas;
        return this._logsCargar();
    }

    cuerpo.innerHTML = this._logsCache.length === 0
        ? '<tr><td colspan="7" class="sin-resultados">No hay logs con esos filtros</td></tr>'
        : this._logsCache.map(l => this._filaLog(l)).join('');

    const desde = total === 0 ? 0 : (estado.pagina - 1) * estado.porPagina + 1;
    const paginador = document.getElementById('paginador-logs');
    if (paginador) paginador.innerHTML = this.renderizarPaginador('logs', {
        total, totalPaginas, pagina: estado.pagina, porPagina: estado.porPagina,
        desde, hasta: Math.min(desde + this._logsCache.length - 1, total)
    });
};

AplicacionSkyHelp.prototype._filaLog = function(l) {
    const { dia, hora } = formatearFechaLog(l.fecha);
    // El mensaje ya incluye la duración; solo se resalta cuando la petición fue lenta.
    const duracion = l.duracionMs >= 1000 ? '<span class="logs-duracion lenta">lenta</span>' : '';
    return `
        <tr>
            <td style="white-space:nowrap;font-size:0.8125rem;">${dia}<br><span style="color:var(--gris-400);">${hora}</span></td>
            <td><span class="insignia-estado ${CLASE_NIVEL_LOG[l.nivel] || 'insignia-gris'}">${escaparHtmlUsuarios(l.nivel)}</span></td>
            <td class="logs-mensaje">${escaparHtmlUsuarios(l.mensaje)} ${duracion}${l.excepcion ? ' <span class="insignia-estado insignia-rojo" style="font-size:0.6875rem;">con excepción</span>' : ''}</td>
            <td style="font-size:0.8125rem;">${escaparHtmlUsuarios(l.usuario || '—')}</td>
            <td style="font-size:0.8125rem;font-family:monospace;color:var(--gris-500);">${escaparHtmlUsuarios(formatearIp(l.direccionIp))}</td>
            <td style="font-size:0.75rem;color:var(--gris-500);font-family:monospace;">${escaparHtmlUsuarios(l.origen)}</td>
            <td><button class="btn btn-secundario" style="padding:0.375rem 0.75rem;font-size:0.8125rem;" onclick="aplicacion._verDetalleLog(${l.idLog})">Detalle</button></td>
        </tr>`;
};

AplicacionSkyHelp.prototype._logsLimpiar = function() {
    ['logs-texto', 'logs-nivel', 'logs-tipo', 'logs-desde', 'logs-hasta'].forEach(id => {
        const el = document.getElementById(id);
        if (el) el.value = '';
    });
    this.irAPagina('logs', 1);
};

AplicacionSkyHelp.prototype._verDetalleLog = function(idLog) {
    const l = (this._logsCache || []).find(x => x.idLog === idLog);
    if (!l) return;
    const { dia, hora } = formatearFechaLog(l.fecha);
    const campo = (etiqueta, valor, ancho = false) => `
        <div ${ancho ? 'style="grid-column:1/-1;"' : ''}>
            <label style="font-size:0.8125rem;font-weight:600;color:var(--gris-500);">${etiqueta}</label>
            <p style="margin-top:0.25rem;word-break:break-word;">${valor}</p>
        </div>`;
    this.abrirModal(`
        <div class="modal-encabezado">
            <h3>Detalle del Log #${l.idLog}</h3>
            <button class="btn-cerrar-modal" onclick="aplicacion.cerrarModal()">✕</button>
        </div>
        <div class="modal-cuerpo">
            <div style="display:grid;grid-template-columns:1fr 1fr;gap:1.25rem;">
                ${campo('Fecha y hora', `${dia} — ${hora}`)}
                ${campo('Nivel', `<span class="insignia-estado ${CLASE_NIVEL_LOG[l.nivel] || 'insignia-gris'}">${escaparHtmlUsuarios(l.nivel)}</span>`)}
                ${campo('Origen', `<code>${escaparHtmlUsuarios(l.origen)}</code>`)}
                ${campo('Usuario', escaparHtmlUsuarios(l.usuario || '— (sin sesión)'))}
                ${campo('Dirección IP', `<code>${escaparHtmlUsuarios(formatearIp(l.direccionIp))}</code>`)}
                ${l.ruta ? campo('Petición', `<code>${escaparHtmlUsuarios(l.metodo || '')} ${escaparHtmlUsuarios(l.ruta)}</code>`, true) : ''}
                ${l.codigoEstado != null ? campo('Código de respuesta', l.codigoEstado) : ''}
                ${l.duracionMs != null ? campo('Duración', `${l.duracionMs} ms`) : ''}
                ${campo('Mensaje', escaparHtmlUsuarios(l.mensaje), true)}
                ${l.excepcion ? campo('Excepción', `<pre class="logs-excepcion">${escaparHtmlUsuarios(l.excepcion)}</pre>`, true) : ''}
            </div>
        </div>
        <div class="modal-pie"><button class="btn btn-secundario" onclick="aplicacion.cerrarModal()">Cerrar</button></div>
    `);
};

// js/modules/paginacion.js
// Paginador genérico del lado del cliente, compartido por las tablas de Tickets, Técnicos,
// Domiciliarios, Usuarios y Auditorías.
//
// Uso en un módulo:
//   1. Al cargar la sección:       this.reiniciarPaginacion('tickets', () => this.filtrarTickets());
//   2. Al dibujar la tabla:        const pag = this.paginar('tickets', listaFiltrada);
//                                  ... pag.items (solo la página actual)
//                                  ... this.renderizarPaginador('tickets', pag)
//   3. Cuando cambia un filtro:    this.irAPagina('tickets', 1)  (o llamar al render tras reiniciar)
//
// El "render" registrado en reiniciarPaginacion es la función que vuelve a dibujar la tabla;
// los botones del paginador la llaman después de cambiar de página o de tamaño.

const TAMANOS_PAGINA = [10, 25, 50, 100];

AplicacionSkyHelp.prototype._estadoPaginacion = function(clave) {
    this._paginacion = this._paginacion || {};
    if (!this._paginacion[clave]) this._paginacion[clave] = { pagina: 1, porPagina: 10, render: null };
    return this._paginacion[clave];
};

// Vuelve a la página 1 (conservando el tamaño elegido) y registra cómo redibujar la tabla.
AplicacionSkyHelp.prototype.reiniciarPaginacion = function(clave, render) {
    const estado = this._estadoPaginacion(clave);
    estado.pagina = 1;
    if (render) estado.render = render;
};

// Corta la lista a la página actual. Si los filtros dejaron menos páginas, ajusta la actual.
AplicacionSkyHelp.prototype.paginar = function(clave, lista) {
    const estado = this._estadoPaginacion(clave);
    const total = (lista || []).length;
    const totalPaginas = Math.max(1, Math.ceil(total / estado.porPagina));
    if (estado.pagina > totalPaginas) estado.pagina = totalPaginas;
    if (estado.pagina < 1) estado.pagina = 1;
    const inicio = (estado.pagina - 1) * estado.porPagina;
    return {
        items: (lista || []).slice(inicio, inicio + estado.porPagina),
        total,
        totalPaginas,
        pagina: estado.pagina,
        porPagina: estado.porPagina,
        desde: total === 0 ? 0 : inicio + 1,
        hasta: Math.min(inicio + estado.porPagina, total)
    };
};

AplicacionSkyHelp.prototype.irAPagina = function(clave, pagina) {
    const estado = this._estadoPaginacion(clave);
    estado.pagina = Math.max(1, parseInt(pagina, 10) || 1);
    if (estado.render) estado.render();
};

AplicacionSkyHelp.prototype.cambiarTamanoPagina = function(clave, porPagina) {
    const estado = this._estadoPaginacion(clave);
    estado.porPagina = parseInt(porPagina, 10) || 10;
    estado.pagina = 1;
    if (estado.render) estado.render();
};

// Números de página a mostrar: siempre la primera, la última y dos alrededor de la actual.
AplicacionSkyHelp.prototype._numerosPaginador = function(actual, total) {
    const paginas = new Set([1, total, actual - 1, actual, actual + 1]);
    if (actual <= 3) [2, 3, 4].forEach(p => paginas.add(p));
    if (actual >= total - 2) [total - 1, total - 2, total - 3].forEach(p => paginas.add(p));
    const ordenadas = [...paginas].filter(p => p >= 1 && p <= total).sort((a, b) => a - b);
    const resultado = [];
    ordenadas.forEach((p, i) => {
        if (i > 0 && p - ordenadas[i - 1] > 1) resultado.push('…');
        resultado.push(p);
    });
    return resultado;
};

// HTML del paginador. Se coloca debajo de la tabla dentro de un contenedor con id
// "paginador-<clave>", para poder reemplazarlo cuando cambian filtros o página.
AplicacionSkyHelp.prototype.renderizarPaginador = function(clave, pag) {
    if (!pag || pag.total === 0) return '';
    const boton = (pagina, contenido, { activo = false, deshabilitado = false, etiqueta = '' } = {}) =>
        `<button type="button" class="paginador-boton${activo ? ' activo' : ''}" ${deshabilitado ? 'disabled' : ''}
            ${etiqueta ? `aria-label="${etiqueta}"` : ''} ${activo ? 'aria-current="page"' : ''}
            onclick="aplicacion.irAPagina('${clave}', ${pagina})">${contenido}</button>`;

    const numeros = pag.totalPaginas > 1
        ? this._numerosPaginador(pag.pagina, pag.totalPaginas).map(p =>
            p === '…' ? '<span class="paginador-elipsis">…</span>' : boton(p, p, { activo: p === pag.pagina })).join('')
        : '';

    return `
        <div class="paginador">
            <div class="paginador-info">
                Mostrando <strong>${pag.desde.toLocaleString('es-CO')}–${pag.hasta.toLocaleString('es-CO')}</strong>
                de <strong>${pag.total.toLocaleString('es-CO')}</strong>
            </div>
            ${pag.totalPaginas > 1 ? `
            <div class="paginador-botones">
                ${boton(pag.pagina - 1, '‹', { deshabilitado: pag.pagina === 1, etiqueta: 'Página anterior' })}
                ${numeros}
                ${boton(pag.pagina + 1, '›', { deshabilitado: pag.pagina === pag.totalPaginas, etiqueta: 'Página siguiente' })}
            </div>` : ''}
            <label class="paginador-tamano">
                Filas por página
                <select onchange="aplicacion.cambiarTamanoPagina('${clave}', this.value)">
                    ${TAMANOS_PAGINA.map(n => `<option value="${n}" ${n === pag.porPagina ? 'selected' : ''}>${n}</option>`).join('')}
                </select>
            </label>
        </div>`;
};

// Normaliza texto para búsquedas: sin mayúsculas ni tildes ("Gómez" encuentra "gomez").
const normalizarBusqueda = (texto) => String(texto ?? '')
    .toLowerCase()
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '');

// js/modules/admin.js
// Gestión de técnicos conectada a la API (con filtros y paginación)

AplicacionSkyHelp.prototype.obtenerContenidoTechnicos = async function() {
    let tecnicos = [];
    let usuarios = [];
    try {
        [tecnicos, usuarios] = await Promise.all([Api.getTecnicos(), Api.getUsuarios()]);
        tecnicos = tecnicos || [];
        usuarios = usuarios || [];
    } catch (e) {
        tecnicos = [];
        usuarios = [];
    }

    // El estado de la cuenta vive en el usuario asociado al técnico.
    this._tecnicosCache = tecnicos.map(t => {
        const u = usuarios.find(u => u.idUsuario === t.idUsuario);
        return {
            ...t,
            nombreMostrado: t.nombreCompleto || t.nombre || u?.nombreCompleto || u?.nombreUsuarios || '',
            correoMostrado: t.correo || u?.correo || '',
            estadoCuenta: u?.estadoCuenta || 'Activo'
        };
    }).sort((a, b) => a.nombreMostrado.localeCompare(b.nombreMostrado, 'es'));

    this.reiniciarPaginacion('tecnicos', () => this.filtrarTecnicos());
    const pag = this.paginar('tecnicos', this._tecnicosCache);

    return `
        <div class="deslizar-arriba">
            <div class="encabezado-tickets">
                <h3>Gestión de Técnicos</h3>
            </div>
            <div class="tarjeta">
                <div class="barra-filtros filtros">
                    <input type="text" id="busqueda-tecnicos" class="entrada-busqueda" placeholder="Buscar por nombre o correo..."
                        oninput="aplicacion.irAPagina('tecnicos', 1)">
                    <select id="filtro-estado-tecnicos" onchange="aplicacion.irAPagina('tecnicos', 1)">
                        <option value="todos">Todos los estados</option>
                        <option value="activo">Activos</option>
                        <option value="inactivo">Inactivos</option>
                    </select>
                    <select id="orden-tecnicos" onchange="aplicacion.irAPagina('tecnicos', 1)">
                        <option value="nombre">Nombre (A–Z)</option>
                        <option value="recientes">Registro más reciente</option>
                        <option value="antiguos">Registro más antiguo</option>
                    </select>
                    <button class="btn btn-secundario btn-limpiar-filtros" onclick="aplicacion.limpiarFiltrosTecnicos()">Limpiar</button>
                </div>
                <div class="contenedor-tabla">
                    <table>
                        <thead>
                            <tr>
                                <th>Técnico</th>
                                <th>Estado</th>
                                <th>Especialidad</th>
                                <th>Acciones</th>
                            </tr>
                        </thead>
                        <tbody id="cuerpo-tabla-tecnicos">${this.renderizarFilasTecnicos(pag.items)}</tbody>
                    </table>
                </div>
                <div id="paginador-tecnicos">${this.renderizarPaginador('tecnicos', pag)}</div>
            </div>
        </div>
    `;
};

AplicacionSkyHelp.prototype.renderizarFilasTecnicos = function(tecnicos) {
    if (!tecnicos || tecnicos.length === 0) {
        const hayTecnicos = (this._tecnicosCache || []).length > 0;
        return `<tr><td colspan="4" class="sin-resultados">${hayTecnicos ? 'Ningún técnico coincide con los filtros' : 'No hay técnicos registrados'}</td></tr>`;
    }
    return tecnicos.map(t => {
        const activo = (t.estadoCuenta || '').toLowerCase() === 'activo';
        return `
            <tr>
                <td>
                    <div class="info-tecnico">
                        <div class="avatar-tecnico">${escaparHtmlUsuarios((t.nombreMostrado || '?').charAt(0))}</div>
                        <div class="datos-tecnico">
                            <div class="nombre-tecnico">${escaparHtmlUsuarios(t.nombreMostrado)}</div>
                            <div class="email-tecnico">${escaparHtmlUsuarios(t.correoMostrado)}</div>
                        </div>
                    </div>
                </td>
                <td><span class="insignia-estado ${activo ? 'insignia-verde' : 'insignia-rojo'}">${activo ? 'Activo' : 'Inactivo'}</span></td>
                <td>${escaparHtmlUsuarios(t.especialidad || 'General')}</td>
                <td>
                    <button class="btn btn-primario" style="padding:0.5rem 1rem;font-size:0.8125rem;"
                        onclick="aplicacion.mostrarToast('Detalle próximamente')">Ver</button>
                </td>
            </tr>`;
    }).join('');
};

AplicacionSkyHelp.prototype.filtrarTecnicos = function() {
    const termino = normalizarBusqueda(document.getElementById('busqueda-tecnicos')?.value.trim() || '');
    const estado = document.getElementById('filtro-estado-tecnicos')?.value || 'todos';
    const orden = document.getElementById('orden-tecnicos')?.value || 'nombre';

    const filtrados = (this._tecnicosCache || []).filter(t =>
        (termino === '' || normalizarBusqueda(`${t.nombreMostrado} ${t.correoMostrado}`).includes(termino)) &&
        (estado === 'todos' || (t.estadoCuenta || '').toLowerCase() === estado));

    const fecha = t => new Date(t.fechaRegistro || 0).getTime();
    if (orden === 'recientes') filtrados.sort((a, b) => fecha(b) - fecha(a));
    else if (orden === 'antiguos') filtrados.sort((a, b) => fecha(a) - fecha(b));
    else filtrados.sort((a, b) => a.nombreMostrado.localeCompare(b.nombreMostrado, 'es'));

    const pag = this.paginar('tecnicos', filtrados);
    const cuerpo = document.getElementById('cuerpo-tabla-tecnicos');
    if (cuerpo) cuerpo.innerHTML = this.renderizarFilasTecnicos(pag.items);
    const paginador = document.getElementById('paginador-tecnicos');
    if (paginador) paginador.innerHTML = this.renderizarPaginador('tecnicos', pag);
};

AplicacionSkyHelp.prototype.limpiarFiltrosTecnicos = function() {
    const valores = { 'busqueda-tecnicos': '', 'filtro-estado-tecnicos': 'todos', 'orden-tecnicos': 'nombre' };
    Object.entries(valores).forEach(([id, v]) => { const el = document.getElementById(id); if (el) el.value = v; });
    this.irAPagina('tecnicos', 1);
};

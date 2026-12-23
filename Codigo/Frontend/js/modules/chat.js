// js/modules/chat.js
// Asistente "Sky" (RAG): botón flotante + panel de chat, visible solo con sesión iniciada.
// core.js llama a ChatSky.sincronizar() cada vez que cambia la vista.

// Nombres legibles de los documentos de la base de conocimiento.
const NOMBRES_FUENTES_SKY = {
    'que-es-skyhelp.md': '¿Qué es SkyHelp?',
    'como-crear-un-ticket.md': 'Cómo crear un ticket',
    'seguimiento-del-ticket.md': 'Seguimiento del ticket',
    'entregas-a-domicilio.md': 'Entregas a domicilio',
    'roles.md': 'Roles de SkyHelp',
    'glosario.md': 'Glosario',
    'faq.md': 'Preguntas frecuentes',
    'administrador.md': 'Guía del administrador',
    'tecnologia.md': 'Tecnología',
    'requisitos.md': 'Requisitos',
    'modelo-de-datos.md': 'Modelo de datos'
};

// Escapa &, <, >, comillas dobles y simples: el texto queda inerte dentro de HTML.
function escaparTextoSky(texto) {
    return String(texto ?? '')
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}

// Markdown mínimo → HTML. SEGURIDAD: primero se escapa TODO el texto y solo después se
// aplican las reglas (negrita, listas, saltos de línea), que únicamente agregan etiquetas fijas.
function convertirMarkdownSky(texto) {
    const lineas = escaparTextoSky(texto).replace(/\r\n?/g, '\n').split('\n');
    const negrita = (s) => s.replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>');
    let html = '';
    let lista = null;   // 'ul' | 'ol' | null
    let parrafo = [];

    const cerrarParrafo = () => {
        if (parrafo.length) { html += `<p>${parrafo.join('<br>')}</p>`; parrafo = []; }
    };
    const cerrarLista = () => {
        if (lista) { html += `</${lista}>`; lista = null; }
    };

    for (const linea of lineas) {
        const recortada = linea.trim();
        const vineta = recortada.match(/^[-*]\s+(.*)$/);
        const numerada = recortada.match(/^(\d+)[.)]\s+(.*)$/);
        const titulo = recortada.match(/^#{1,6}\s+(.*)$/);

        if (vineta || numerada) {
            cerrarParrafo();
            const tipo = vineta ? 'ul' : 'ol';
            if (lista !== tipo) {
                cerrarLista();
                const inicio = numerada ? parseInt(numerada[1], 10) : 1;
                html += (tipo === 'ol' && inicio > 1) ? `<ol start="${inicio}">` : `<${tipo}>`;
                lista = tipo;
            }
            html += `<li>${negrita(vineta ? vineta[1] : numerada[2])}</li>`;
        } else if (!recortada) {
            cerrarParrafo();
            cerrarLista();
        } else {
            cerrarLista();
            // Los títulos markdown (#) se muestran como texto en negrita.
            parrafo.push(titulo ? `<strong>${negrita(titulo[1])}</strong>` : negrita(recortada));
        }
    }
    cerrarParrafo();
    cerrarLista();
    return html;
}

// "seguimiento-del-ticket.md" → "Seguimiento del ticket"; si no está en el mapa,
// se quita ".md" y los guiones pasan a espacios. Sin repetidos.
function nombresFuentesSky(fuentes) {
    if (!Array.isArray(fuentes)) return [];
    const nombres = fuentes
        .filter(f => typeof f === 'string' && f.trim())
        .map(f => NOMBRES_FUENTES_SKY[f.trim()] || f.trim().replace(/\.md$/i, '').replace(/-/g, ' '));
    return [...new Set(nombres)];
}

const ChatSky = {
    CLAVE_HISTORIAL: 'skyhelp_chat_sky',
    MAX_CARACTERES: 500,
    MENSAJE_BIENVENIDA: '¡Hola! Soy Sky, el asistente de SkyHelp. Pregúntame cómo usar el sistema.',
    SUGERENCIAS: ['¿Cómo creo un ticket?', 'Olvidé mi contraseña'],

    historial: [],      // [{ autor: 'usuario'|'sky', texto, fuentes?, error? }]
    enviando: false,
    abierto: false,
    el: null,           // referencias a los nodos del DOM (null = chat no montado)
    generacion: 0,      // cambia al destruir: descarta respuestas de una sesión anterior

    // Punto de entrada desde core.js (mostrarVista).
    sincronizar(visible) {
        if (visible && Api.getToken()) {
            this.montar();
            this.el.raiz.hidden = false;
        } else if (!Api.getToken()) {
            this.destruir();        // sin sesión: el chat desaparece y se limpia
        } else if (this.el) {
            this.cerrar(false);
            this.el.raiz.hidden = true;
        }
    },

    montar() {
        if (this.el) return;
        this.historial = this.leerHistorial();

        const raiz = document.createElement('div');
        raiz.className = 'chat-sky';
        raiz.innerHTML = `
            <button type="button" class="chat-sky-boton" aria-label="Abrir chat con Sky"
                    aria-expanded="false" aria-controls="chat-sky-panel">
                <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="currentColor"
                     stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                    <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/>
                </svg>
            </button>
            <section id="chat-sky-panel" class="chat-sky-panel" role="dialog" aria-label="Chat con Sky" hidden>
                <header class="chat-sky-cabecera">
                    <div class="chat-sky-avatar" aria-hidden="true">S</div>
                    <div class="chat-sky-titulos">
                        <h2 class="chat-sky-titulo">Sky</h2>
                        <p class="chat-sky-subtitulo">Asistente de SkyHelp</p>
                    </div>
                    <button type="button" class="chat-sky-cerrar" aria-label="Cerrar chat">
                        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"
                             stroke-width="2" stroke-linecap="round" aria-hidden="true">
                            <line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/>
                        </svg>
                    </button>
                </header>
                <div class="chat-sky-mensajes" role="log" aria-live="polite" aria-relevant="additions"
                     aria-label="Conversación con Sky"></div>
                <div class="chat-sky-sugerencias"></div>
                <form class="chat-sky-pie" novalidate>
                    <p class="chat-sky-error-entrada" id="chat-sky-error-entrada" role="alert" hidden></p>
                    <div class="chat-sky-fila-entrada">
                        <textarea class="chat-sky-entrada" rows="1" maxlength="${this.MAX_CARACTERES}"
                                  placeholder="Escríbele a Sky…" aria-label="Mensaje para Sky"
                                  aria-describedby="chat-sky-error-entrada"></textarea>
                        <button type="submit" class="chat-sky-enviar" aria-label="Enviar">
                            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"
                                 stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                                <line x1="22" y1="2" x2="11" y2="13"/><polygon points="22 2 15 22 11 13 2 9 22 2"/>
                            </svg>
                        </button>
                    </div>
                </form>
            </section>`;
        document.body.appendChild(raiz);

        this.el = {
            raiz,
            boton: raiz.querySelector('.chat-sky-boton'),
            panel: raiz.querySelector('.chat-sky-panel'),
            cerrar: raiz.querySelector('.chat-sky-cerrar'),
            mensajes: raiz.querySelector('.chat-sky-mensajes'),
            sugerencias: raiz.querySelector('.chat-sky-sugerencias'),
            formulario: raiz.querySelector('.chat-sky-pie'),
            entrada: raiz.querySelector('.chat-sky-entrada'),
            enviar: raiz.querySelector('.chat-sky-enviar'),
            error: raiz.querySelector('.chat-sky-error-entrada')
        };

        // Chips de preguntas sugeridas (texto fijo, pero igual se inserta con textContent).
        this.SUGERENCIAS.forEach(texto => {
            const chip = document.createElement('button');
            chip.type = 'button';
            chip.className = 'chat-sky-chip';
            chip.textContent = texto;
            chip.addEventListener('click', () => this.enviar(texto));
            this.el.sugerencias.appendChild(chip);
        });

        this.el.boton.addEventListener('click', () => (this.abierto ? this.cerrar() : this.abrir()));
        this.el.cerrar.addEventListener('click', () => this.cerrar());
        this.el.panel.addEventListener('keydown', (e) => {
            if (e.key === 'Escape') { e.stopPropagation(); this.cerrar(); }
        });
        this.el.formulario.addEventListener('submit', (e) => {
            e.preventDefault();
            this.enviar(this.el.entrada.value);
        });
        this.el.entrada.addEventListener('keydown', (e) => {
            // Enter envía; Shift+Enter hace salto de línea. No interfiere con la composición (IME).
            if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
                e.preventDefault();
                this.enviar(this.el.entrada.value);
            }
        });
        this.el.entrada.addEventListener('input', () => {
            this.ocultarErrorEntrada();
            this.ajustarAlturaEntrada();
        });

        this.pintarHistorial();
    },

    destruir() {
        this.generacion++;
        this.historial = [];
        this.enviando = false;
        this.abierto = false;
        try { sessionStorage.removeItem(this.CLAVE_HISTORIAL); } catch { /* sin almacenamiento */ }
        if (this.el) {
            this.el.raiz.remove();
            this.el = null;
        }
    },

    abrir() {
        if (!this.el) return;
        this.abierto = true;
        this.el.panel.hidden = false;
        this.el.boton.setAttribute('aria-expanded', 'true');
        this.el.boton.setAttribute('aria-label', 'Cerrar chat con Sky');
        this.desplazarAlFinal();
        this.el.entrada.focus();
    },

    cerrar(devolverFoco = true) {
        if (!this.el) return;
        this.abierto = false;
        this.el.panel.hidden = true;
        this.el.boton.setAttribute('aria-expanded', 'false');
        this.el.boton.setAttribute('aria-label', 'Abrir chat con Sky');
        if (devolverFoco) this.el.boton.focus();
    },

    // ---------- Historial (memoria + sessionStorage) ----------

    leerHistorial() {
        try {
            const datos = JSON.parse(sessionStorage.getItem(this.CLAVE_HISTORIAL) || '[]');
            return Array.isArray(datos) ? datos.filter(m => m && typeof m.texto === 'string') : [];
        } catch {
            return [];
        }
    },

    guardarHistorial() {
        try { sessionStorage.setItem(this.CLAVE_HISTORIAL, JSON.stringify(this.historial)); }
        catch { /* almacenamiento lleno o bloqueado: el historial sigue en memoria */ }
    },

    agregarMensaje(mensaje) {
        this.historial.push(mensaje);
        this.guardarHistorial();
        this.el.mensajes.appendChild(this.crearBurbuja(mensaje));
        this.actualizarSugerencias();
        this.desplazarAlFinal();
    },

    pintarHistorial() {
        const { mensajes } = this.el;
        mensajes.textContent = '';
        mensajes.appendChild(this.crearBurbuja({ autor: 'sky', texto: this.MENSAJE_BIENVENIDA }));
        this.historial.forEach(m => mensajes.appendChild(this.crearBurbuja(m)));
        this.actualizarSugerencias();
    },

    // ---------- Render ----------

    crearBurbuja(mensaje) {
        const burbuja = document.createElement('div');
        const esUsuario = mensaje.autor === 'usuario';
        burbuja.className = 'chat-sky-burbuja ' + (esUsuario ? 'chat-sky-burbuja--usuario' : 'chat-sky-burbuja--sky');
        if (mensaje.error) burbuja.classList.add('chat-sky-burbuja--error');

        const contenido = document.createElement('div');
        contenido.className = 'chat-sky-contenido';
        if (esUsuario || mensaje.error) {
            contenido.textContent = mensaje.texto;              // texto tal cual, sin HTML
        } else {
            contenido.innerHTML = convertirMarkdownSky(mensaje.texto); // ya escapado dentro
        }
        burbuja.appendChild(contenido);

        const nombres = esUsuario ? [] : nombresFuentesSky(mensaje.fuentes);
        if (nombres.length) {
            const fuentes = document.createElement('p');
            fuentes.className = 'chat-sky-fuentes';
            fuentes.textContent = 'Fuente: ' + nombres.join(', ');
            burbuja.appendChild(fuentes);
        }
        return burbuja;
    },

    mostrarEscribiendo() {
        const indicador = document.createElement('div');
        indicador.className = 'chat-sky-burbuja chat-sky-burbuja--sky chat-sky-escribiendo';
        indicador.innerHTML = '<span class="chat-sky-texto-escribiendo">Sky está escribiendo…</span>'
            + '<span class="chat-sky-puntos" aria-hidden="true"><span></span><span></span><span></span></span>';
        this.el.mensajes.appendChild(indicador);
        this.desplazarAlFinal();
        return indicador;
    },

    actualizarSugerencias() {
        const yaPregunto = this.historial.some(m => m.autor === 'usuario');
        this.el.sugerencias.hidden = yaPregunto;
    },

    actualizarEstadoEnvio() {
        this.el.enviar.disabled = this.enviando;
        this.el.sugerencias.querySelectorAll('button').forEach(b => { b.disabled = this.enviando; });
        this.el.panel.setAttribute('aria-busy', this.enviando ? 'true' : 'false');
    },

    mostrarErrorEntrada(texto) {
        this.el.error.textContent = texto;
        this.el.error.hidden = false;
        this.el.entrada.setAttribute('aria-invalid', 'true');
    },

    ocultarErrorEntrada() {
        if (this.el.error.hidden) return;
        this.el.error.hidden = true;
        this.el.error.textContent = '';
        this.el.entrada.removeAttribute('aria-invalid');
    },

    ajustarAlturaEntrada() {
        const entrada = this.el.entrada;
        entrada.style.height = 'auto';
        entrada.style.height = Math.min(entrada.scrollHeight, 120) + 'px';
    },

    desplazarAlFinal() {
        const { mensajes } = this.el;
        mensajes.scrollTop = mensajes.scrollHeight;
    },

    // ---------- Envío ----------

    async enviar(texto) {
        if (!this.el || this.enviando) return;
        const pregunta = String(texto || '').trim();

        if (!pregunta) {
            this.mostrarErrorEntrada('Escribe una pregunta para Sky.');
            this.el.entrada.focus();
            return;
        }
        if (pregunta.length > this.MAX_CARACTERES) {
            this.mostrarErrorEntrada(`La pregunta no puede superar ${this.MAX_CARACTERES} caracteres.`);
            return;
        }

        this.ocultarErrorEntrada();
        this.el.entrada.value = '';
        this.ajustarAlturaEntrada();
        this.agregarMensaje({ autor: 'usuario', texto: pregunta });

        const generacion = this.generacion;
        this.enviando = true;
        this.actualizarEstadoEnvio();
        const indicador = this.mostrarEscribiendo();
        let sesionVencida = false;

        try {
            const datos = await Api.preguntarSky(pregunta);
            if (generacion !== this.generacion) return;   // se cerró sesión mientras tanto
            indicador.remove();
            const respuesta = (datos && typeof datos.respuesta === 'string') ? datos.respuesta.trim() : '';
            if (respuesta) {
                this.agregarMensaje({ autor: 'sky', texto: respuesta, fuentes: datos.fuentes || [] });
            } else {
                this.agregarMensaje({ autor: 'sky', texto: 'No pude responder ahora. Intenta de nuevo.', error: true });
            }
        } catch (error) {
            if (generacion !== this.generacion) return;
            indicador.remove();
            sesionVencida = error.status === 401;
            this.agregarMensaje({ autor: 'sky', texto: this.mensajeDeError(error), error: true });
        } finally {
            if (generacion === this.generacion && this.el) {
                indicador.remove();
                this.enviando = sesionVencida;   // con la sesión vencida ya no se permite enviar
                this.actualizarEstadoEnvio();
                if (this.abierto && !sesionVencida) this.el.entrada.focus();
            }
        }

        // Mismo mecanismo que usa api.js ante un 401: limpiar la sesión y recargar.
        // Se espera un momento para que el usuario alcance a leer el aviso.
        if (sesionVencida) {
            setTimeout(() => {
                Api.limpiarSesion();
                window.location.reload();
            }, 2500);
        }
    },

    mensajeDeError(error) {
        switch (error && error.status) {
            case 401: return 'Tu sesión venció. Inicia sesión de nuevo.';
            case 429:
            case 503: return 'Sky está ocupado. Intenta de nuevo en un minuto.';
            case 400: return error.message || 'No pude responder ahora. Intenta de nuevo.';
            default:  return 'No pude responder ahora. Intenta de nuevo.';
        }
    }
};

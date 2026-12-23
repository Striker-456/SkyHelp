// js/modules/core.js
// Clase base y métodos iniciales de SkyHelp

class AplicacionSkyHelp {
    constructor() {
        this.vistaActual = 'inicio';
        this.usuarioActual = null;
        this.seccionActual = 'dashboard';
        this.barraLateralAbierta = true;
        
        this.inicializar();
    }
    
    inicializar() {
        // Restaurar tema guardado
        if (localStorage.getItem('skyhelp-tema') === 'oscuro') {
            document.body.classList.add('modo-oscuro');
            this.aplicarTemaALogos(true);
        }
        // Manejar navegación con flechas del navegador
        window.addEventListener('popstate', (e) => {
            if (this.usuarioActual && e.state?.seccion) {
                this.cargarContenido(e.state.seccion);
                // Actualizar nav activo
                document.querySelectorAll('.item-nav').forEach(item => {
                    item.classList.toggle('activo', item.dataset.seccion === e.state.seccion);
                });
                const titulos = { dashboard:'Dashboard', tickets:'Gestión de Tickets', tecnicos:'Gestión de Técnicos', domiciliarios:'Gestión de Domiciliarios', usuarios:'Gestión de Usuarios', auditoria:'Auditorías', reportes:'Reportes', estadisticas:'Estadísticas', configuracion:'Configuración', perfil:'Mi Perfil', historial:'Historial de Entregas' };
                const titulo = document.getElementById('titulo-pagina');
                if (titulo) titulo.textContent = titulos[e.state.seccion] || 'Dashboard';
            }
        });
        document.addEventListener('keydown', (e) => {
            if (e.key === 'Escape') this.cerrarModal();
        });
        // Si la URL trae ?token=... es que el usuario abrió el enlace del correo de recuperación.
        if (this.detectarTokenRecuperacion && this.detectarTokenRecuperacion()) {
            return;
        }
        // Intentar restaurar sesión antes de mostrar inicio
        if (!this.restaurarSesion()) {
            this.mostrarVista('inicio');
        }
    }
    
    // Gestión de Vistas
    mostrarVista(nombreVista) {
        // Si intenta mostrar la landing page pero ya hay sesión activa, redirige al dashboard
        if (nombreVista === 'inicio' && this.usuarioActual) {
            this.mostrarApp();
            return;
        }
        
        const vistas = document.querySelectorAll('.vista');
        vistas.forEach(vista => vista.classList.remove('activa'));
        
        const vistaObjetivo = document.getElementById(`pagina-${nombreVista}`) || document.getElementById(`vista-${nombreVista}`);
        if (vistaObjetivo) {
            vistaObjetivo.classList.add('activa');
            this.vistaActual = nombreVista;
            
            // Si se muestra la vista de aplicación, asegúrate de que la barra lateral esté abierta
            if (nombreVista === 'aplicacion') {
                setTimeout(() => {
                    const barraLateral = document.getElementById('barra-lateral');
                    if (barraLateral) {
                        barraLateral.classList.remove('minimizada');
                        this.barraLateralAbierta = true;
                    }
                }, 100);
            }
        }

        // Asistente Sky: solo dentro de la aplicación con sesión iniciada (se limpia al salir).
        if (typeof ChatSky !== 'undefined') {
            ChatSky.sincronizar(this.vistaActual === 'aplicacion' && !!this.usuarioActual);
        }
    }
    
    mostrarInicio() {
        this.mostrarVista('inicio');
    }
    
    mostrarLogin() {
        this.mostrarVista('login');
    }
    
    mostrarApp() {
        this.mostrarVista('aplicacion');
        this.inicializarBarraLateral();
        this.navegarA('dashboard');
    }
    
    // Gestión de Pestañas
    cambiarPestana(nombrePestana) {
        const pestanas = document.querySelectorAll('.pestana');
        const contenidosPestana = document.querySelectorAll('.contenido-pestana');
        
        pestanas.forEach(pestana => {
            if (pestana.dataset.pestana === nombrePestana) {
                pestana.classList.add('activa');
            } else {
                pestana.classList.remove('activa');
            }
        });
        
        contenidosPestana.forEach(contenido => {
            if (contenido.id === `pestana-${nombrePestana}`) {
                contenido.classList.add('activa');
            } else {
                contenido.classList.remove('activa');
            }
        });
    }
    
    // Alternar Contraseña
    alternarContrasena(idInput) {
        const input = document.getElementById(idInput);
        if (input.type === 'password') {
            input.type = 'text';
        } else {
            input.type = 'password';
        }
    }
    
    // Carga
    mostrarCarga() {
        const pantallaCarga = document.getElementById('pantalla-carga');
        pantallaCarga.classList.remove('oculto');
    }
    
    ocultarCarga() {
        const pantallaCarga = document.getElementById('pantalla-carga');
        pantallaCarga.classList.add('oculto');
    }
}

AplicacionSkyHelp.prototype.aplicarTemaALogos = function(oscuro) {
    // Intercambia el logo entre JPG (fondo blanco) y PNG transparente
    // segun el tema activo dentro de la app.
    const sufijo = oscuro ? 'logo-transparente.png' : 'logo.jpg';
    document.querySelectorAll('img.logo-img-clara').forEach(img => {
        const destino = img.getAttribute('src').replace(/logo-transparente\.png|logo\.jpg/, sufijo);
        if (destino !== img.getAttribute('src')) img.setAttribute('src', destino);
    });
};

AplicacionSkyHelp.prototype.alternarModoOscuro = function() {
    const oscuro = document.body.classList.toggle('modo-oscuro');
    localStorage.setItem('skyhelp-tema', oscuro ? 'oscuro' : 'claro');
    document.querySelectorAll('.icono-luna').forEach(el => el.style.display = oscuro ? 'none' : '');
    document.querySelectorAll('.icono-sol').forEach(el => el.style.display = oscuro ? '' : 'none');
    this.aplicarTemaALogos(oscuro);
};

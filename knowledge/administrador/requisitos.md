# Requisitos de SkyHelp

## Requisitos funcionales (22)
**Usuarios y acceso**
- RF01 Autenticación: inicio de sesión con correo y contraseña; devuelve un token JWT con el rol (30 minutos).
- RF02 Registro: cualquier persona puede crear su cuenta; la contraseña se guarda con BCrypt y el correo es único.
- RF03 Gestión de usuarios: el administrador lista, actualiza (rol y estado de cuenta) y elimina usuarios.
- RF04 Gestión del perfil propio: cada usuario cambia su nombre, correo y contraseña.
- RF05 Gestión de roles: cuatro roles (Administrador, Tecnico, Domiciliario, Usuario).
- RF06 Control de acceso por rol: cada operación y cada módulo se restringen según el rol.

**Tickets**
- RF07 Creación de tickets: el cliente indica equipo, descripción de la falla, prioridad y dirección de entrega. El ticket nace en estado "Abierto" con número consecutivo único.
- RF08 Consulta de tickets: el administrador ve todos, el cliente los propios y el técnico los asignados.
- RF09 Asignación de técnico: la hace el administrador.
- RF10 Diagnóstico técnico: el técnico inicia y finaliza el diagnóstico y registra falla encontrada, pruebas, observaciones y recomendaciones. Sin diagnóstico no se puede asignar domiciliario.
- RF11 Seguimiento por etapas: 10 etapas fijas con porcentaje de 0 a 100 %; cada cambio queda registrado con fecha.
- RF12 Estados del ticket: Abierto, Pendiente, En preparacion, En ruta y Resuelto. "Resuelto" fija la fecha de cierre.
- RF13 Mantenimiento de tickets: el administrador modifica y elimina; el usuario edita los detalles permitidos.

**Técnicos, domiciliarios y entregas**
- RF14 Gestión de técnicos (perfil asociado a un usuario, uno por usuario).
- RF15 Gestión de domiciliarios (nombre, teléfono, correo y estado de actividad).
- RF16 Asignación de domiciliario y creación del pedido: genera un pedido "Asignado" y deja el ticket "En ruta".
- RF17 Gestión y consulta de pedidos; el domiciliario ve sus entregas.
- RF18 Confirmación de entrega: el pedido pasa a "Entregado" y el ticket se cierra como "Resuelto".

**Administración**
- RF19 Auditoría de operaciones críticas (usuario, evento, tabla, descripción, fecha e IP).
- RF20 Generación de reportes de cinco tipos: Tickets, Usuarios, Actividad, Auditorías y Rendimiento, por rango de fechas.
- RF21 Exportación de reportes a CSV, Excel (.xlsx) o PDF.
- RF22 Estadísticas: tickets por estado, resueltos y rendimiento, filtrables por fechas.

## Funciones adicionales que incluye el sistema (según el manual de usuario)
- Recuperación de contraseña por correo (enlace de 1 hora, de un solo uso).
- Eliminar y restaurar usuarios (los eliminados no pueden ingresar y conservan su historial).
- Sección Logs del sistema (registro técnico de 30 días).
- Sección Configuración (datos de la empresa y zona horaria).
- Modo claro y oscuro.

## Requisitos no funcionales (13)
- RNF01 Seguridad: contraseñas con BCrypt (implementado).
- RNF02 Seguridad: sesión con JWT y rol, 30 minutos (implementado).
- RNF03 Seguridad: límites de solicitudes: 10 por minuto en inicio de sesión y registro, 5 cada 15 minutos en recuperación de contraseña y 300 por minuto por usuario en el uso general (implementado).
- RNF04 Seguridad: autorización por rol y datos sensibles protegidos (implementado).
- RNF05 Trazabilidad: tabla de auditoría con usuario, fecha, IP y descripción (implementado).
- RNF06 Rendimiento: meta de 500 usuarios concurrentes (parcial: sin pruebas de carga).
- RNF07 Mantenibilidad: arquitectura en capas con inyección de dependencias (implementado).
- RNF08 Fiabilidad: manejador global de excepciones (implementado).
- RNF09 Integridad de datos: llaves foráneas con borrado definido e índices únicos (implementado).
- RNF10 Portabilidad: despliegue con Docker Compose (implementado).
- RNF11 Usabilidad: aplicación web de una sola página, sin instalación (implementado).
- RNF12 Interoperabilidad: API REST con Swagger; reportes en CSV, XLSX y PDF (implementado).
- RNF13 Respaldo: copias de seguridad de la base de datos como procedimiento operativo (pendiente de automatizar).

# Modelo de datos de SkyHelp (información técnica)

La base de datos tiene 10 tablas. Todas usan identificadores únicos (GUID) como llave primaria.

## Usuarios y roles
- **Roles:** catálogo de los cuatro roles (Administrador, Tecnico, Domiciliario, Usuario). El nombre del rol es único.
- **Usuarios:** cuentas del sistema. Campos principales: nombre de usuario, nombre completo, correo (único, sirve para iniciar sesión), contraseña (hash BCrypt), estado de cuenta (Activo o Inactivo) y teléfono. Cada usuario pertenece a un rol.
- **Tecnicos:** perfil de técnico de un usuario. Relación uno a uno con Usuarios. En la interfaz del administrador se muestran también su estado (Activo o Inactivo) y su especialidad.
- **Domiciliarios:** perfil de domiciliario de un usuario, con nombre, teléfono, correo y estado de actividad. Relación uno a uno con Usuarios.

## Tickets
- **EstadosTickets:** catálogo de los cinco estados del ticket (Abierto, Pendiente, En preparacion, En ruta, Resuelto).
- **Tickets:** la solicitud de soporte. Tiene número de ticket consecutivo y único, descripción, categoría (tipo de equipo), prioridad, fechas de creación, diagnóstico y cierre, y los datos del diagnóstico (falla encontrada, pruebas realizadas, observaciones y recomendaciones), más la dirección de entrega. Se relaciona con un estado, el usuario que la creó, el técnico asignado y el domiciliario asignado.
- **ProgresoTickets:** cada avance de un ticket: etapa, porcentaje, descripción, fecha y técnico que lo registró. Las 10 etapas son una lista fija en el código, no una tabla.

## Entregas
- **Pedidos:** orden de entrega a domicilio. Tiene número de pedido único, cliente, domiciliario, fecha, dirección de entrega, estado (Asignado o Entregado), observaciones, ticket asociado y fecha de entrega.

## Auditoría y reportes
- **Auditoria:** registra las operaciones críticas: usuario, tipo de evento, tabla afectada, registro afectado, descripción, fecha y dirección IP.
- **Reportes:** reportes generados por el administrador: título, tipo, fecha de generación, usuario que lo generó y contenido en JSON.

## Relaciones principales
- Un rol tiene muchos usuarios; un rol con usuarios asignados no se puede eliminar.
- Un usuario tiene como máximo un perfil de técnico y uno de domiciliario.
- Un usuario (cliente) crea muchos tickets.
- Un ticket tiene un estado, puede tener un técnico y un domiciliario, y muchos registros de progreso (se eliminan en cascada con el ticket).
- Un domiciliario tiene muchos pedidos.
- Un usuario genera muchos eventos de auditoría y muchos reportes.

# Guía del Administrador

El administrador es el rol con acceso completo a SkyHelp. Su menú lateral tiene estas secciones.

| Sección | Para qué sirve |
|---|---|
| Dashboard | Resumen de tickets (totales, pendientes, cerrados, críticos) y tickets más recientes. |
| Tickets | Crear, buscar, editar, asignar y resolver tickets. |
| Técnicos | Consultar el equipo técnico, su estado (Activo o Inactivo) y su especialidad. |
| Domiciliarios | Consultar la carga de entregas y asignar los equipos listos para entregar. |
| Usuarios | Crear, editar, desactivar, eliminar y restaurar cuentas. |
| Auditorías | Historial de acciones de negocio: quién hizo qué, cuándo y desde qué IP. |
| Reportes | Generar reportes y exportarlos a PDF, Excel o CSV. |
| Estadísticas | Indicadores y gráficas de rendimiento por periodo. |
| Logs | Registro técnico del servidor: peticiones, advertencias y errores. |
| Configuración | Datos generales de la empresa y zona horaria. |

## Dashboard
Muestra cuatro indicadores: Tickets Totales, Pendientes (esperan diagnóstico o una acción posterior), Cerrados (resueltos) y Críticos (prioridad Crítica). Debajo está la tabla de Tickets Recientes, donde se puede Ver el detalle, Asignar Técnico (si aún no tiene) o Resolver.

## Tickets
- **Asignar técnico:** en un ticket Abierto, "Asignar Técnico" → elegir un técnico activo → "Asignar". El ticket pasa a Pendiente.
- **Editar:** cambia categoría o equipo, prioridad, descripción o estado. El cambio queda en Auditorías.
- **Resolver:** pide confirmación y pasa el ticket a Resuelto. Normalmente un ticket se resuelve solo cuando el domiciliario confirma la entrega; Resolver manualmente se usa solo si el problema se solucionó sin entrega.
- **Buscar y filtrar:** por texto (número, equipo, problema o cliente), por estado y por prioridad; la tabla se puede paginar de 10 a 100 filas.

## Domiciliarios
Muestra el estado, teléfono y carga de cada domiciliario (entregas en curso y entregadas) y la tabla "Diagnósticos listos para asignar". Al asignar un domiciliario, el ticket pasa a En ruta.

## Usuarios
- **Crear:** "Nuevo Usuario" → nombre completo, rol, correo y contraseña (obligatorios) y teléfono (opcional) → "Crear Usuario". Conviene entregar la contraseña inicial por un canal seguro y pedir que la cambien en Mi perfil.
- **Editar:** nombre, nombre de usuario, correo, rol o estado. Si "Nueva Contraseña" queda vacía, se conserva la actual.
- **Inactivo:** la persona no puede ingresar pero conserva sus datos.
- **Eliminar:** la cuenta sale de la lista y no puede ingresar, pero no se borra su historial (tickets, auditorías).
- **Restaurar:** en la pestaña "Eliminados", se marcan una o varias cuentas y se usa "Restaurar".
- Para crear un técnico o un domiciliario o cambiar su estado se usa esta sección, con el rol correspondiente.

## Auditorías
Registra quién creó o modificó un ticket, quién cambió un usuario, quién inició o cerró sesión y los inicios de sesión fallidos. Se filtra por acción (Crear, Actualizar, Eliminar, Inicio de sesión, Inicio de sesión fallido, Cierre de sesión), módulo (Tickets, Usuarios, Técnicos, Pedidos, Reportes, Auth) y rango de fechas. Cada registro muestra fecha y hora, usuario, acción, módulo, descripción y dirección IP.

## Reportes
Cinco tipos: Tickets, Usuarios, Actividad, Auditorías y Rendimiento. Se puede limitar el periodo con "Desde" y "Hasta", y luego "Generar reporte". Aparece en "Reportes Recientes" con estado Completado y se descarga en PDF, Excel o CSV.

## Estadísticas
Con un rango de fechas y "Aplicar" se recalculan: tarjetas (Total Tickets, Resueltos, Pendientes, Usuarios Activos, Críticos/Altos), distribución por estado con la tasa de resolución, tickets por prioridad, resueltos vs pendientes mes a mes y resumen de rendimiento por técnico (total, resueltos, activos, efectividad y tiempo promedio de resolución).

## Logs del sistema
Registro técnico del servidor: cada petición a la API con su resultado y duración, advertencias y errores. Se conservan 30 días. Las tarjetas de las últimas 24 horas cuentan Información, Advertencias, Errores y Peticiones lentas. Sirve para diagnosticar problemas, por ejemplo un correo de recuperación que no llegó (filtrar por nivel Error y buscar "No se pudo enviar el correo").

## Configuración
Nombre de la Empresa, Email de Contacto, Teléfono, Dirección y Zona Horaria (America/Bogota, America/Mexico_City o America/Lima).

# Tecnología de SkyHelp (información técnica)

## Arquitectura
SkyHelp tiene tres componentes que se comunican por una API REST protegida con tokens JWT:
- **Frontend:** aplicación web de una sola página (HTML, CSS y JavaScript sin frameworks), con menús y vistas distintas según el rol.
- **Backend (API):** ASP.NET Core sobre .NET 8, en C#. Sigue una arquitectura en capas: Controllers → Services → Repositories, con inyección de dependencias por interfaces.
- **Base de datos:** relacional. La versión documentada usa SQL Server 2022 con Entity Framework Core 9. En el despliegue en la nube del proyecto se usa PostgreSQL en Supabase, con la API en Render y el frontend en Vercel.

## Seguridad
- Contraseñas guardadas con hash BCrypt (librería BCrypt.Net-Next). Los hashes SHA-256 antiguos se migran automáticamente al iniciar sesión.
- Sesión con JWT que incluye el rol del usuario y dura 30 minutos.
- Limitador de peticiones (rate limiter): inicio de sesión y registro, 10 intentos por minuto desde la misma conexión; recuperación de contraseña, 5 solicitudes cada 15 minutos; uso general, 300 peticiones por minuto por usuario con sesión iniciada. Al excederse aparece el mensaje «Demasiadas solicitudes» con el tiempo de espera.
- Recuperación de contraseña por correo: el enlace caduca en 1 hora y es de un solo uso; la pantalla responde igual exista o no la cuenta, para no revelar qué correos están registrados.
- Reglas de contraseña: mínimo 8 caracteres, una mayúscula, un número y un carácter especial.
- Los inicios de sesión fallidos quedan en Auditorías y en Logs, con el correo usado y la IP.
- Autorización por rol en cada endpoint. Las respuestas son 401 (no autenticado) o 403 (sin permiso).
- Los datos sensibles (rol, estado de cuenta y hash) no se exponen a usuarios que no son administradores.
- Manejador global de excepciones: la API responde con errores controlados sin mostrar trazas internas.

## Despliegue con Docker
En el entorno local se levanta con Docker Compose, con tres servicios: la API (puerto 5191), el frontend con Nginx (puerto 3000) y SQL Server 2022 (puerto 1433).

## Librerías destacadas
- ClosedXML y QuestPDF para exportar reportes a Excel y PDF; también se exporta a CSV.
- Swagger/OpenAPI para documentar la API.

## Capacidad
El diseño apunta a 500 usuarios concurrentes. Es una meta de diseño; no se ha medido con pruebas de carga.

## Auditoría y logs
Auditorías registra las acciones de negocio (quién, qué, cuándo y desde qué IP). Logs registra la actividad técnica del servidor (peticiones, advertencias y errores) y se conserva 30 días. En pruebas locales la IP aparece como «Este equipo»; en la versión publicada se registra la IP pública real.

## Qué no incluye esta versión
No incluye integración con sistemas empresariales (ERP). El único correo que envía el sistema es el de recuperación de contraseña.

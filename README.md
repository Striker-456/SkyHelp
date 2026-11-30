
# SkyHelp CRM
Sistema CRM para gestión de tickets de soporte técnico, reparación y entrega de equipos electrónicos.

#URL
https://sky-help-fronted.vercel.app/#tickets 
## Estructura del repositorio

```
Codigo/
├── Backend/     API .NET 8 (Controllers → Services/Repositories → DTOs, EF Core + PostgreSQL)
├── Frontend/    Frontend vanilla JS (sin build step), un módulo por dominio en js/modules/
├── docker-compose.yml
└── .env.example

docs/design-reference/H1/   Referencia de diseño (prototipo Figma Make) — proyecto Vite/React
                             aparte, no se compila ni se importa desde Codigo/.
```

Ver `Codigo/Frontend/README.md` para el detalle del frontend.

## Levantar el proyecto en local

### Backend (API)

```bash
cd Codigo/Backend
dotnet user-secrets set "Jwt:Key" "<clave-de-al-menos-32-caracteres>"
dotnet user-secrets set "Jwt:Issuer" "SkyHelp"
dotnet user-secrets set "Jwt:Audience" "SkyHelpClientes"
dotnet user-secrets set "ConnectionStrings:SQL" "Host=localhost;Port=5432;Database=skyhelp;Username=<usuario>;Password=<contraseña>"
dotnet run   # al arrancar aplica la migración: crea tablas, roles, estados y admin inicial
```

Migraciones: hay una sola, `Migrations/<fecha>_InitialCreate`. Para cambios de modelo:
`dotnet ef migrations add <Nombre>` (la API las aplica sola al iniciar).

Base de datos: **PostgreSQL** (13 o superior; usa la extensión `citext`, que el usuario dueño de la BD
puede crear sin ser superusuario). Admin inicial del seed: `admin@skyhelp.com`.

La API queda en `http://localhost:5191` y sirve también el frontend en esa misma dirección
(Swagger solo en entorno de desarrollo).

Datos de demostración (opcional): `psql -d skyhelp -f Codigo/Herramientas/DatosDemo.sql`.

### Frontend

Es HTML/CSS/JS estático, sin paso de compilación. Basta con servirlo con cualquier servidor estático:

```bash
cd Codigo/Frontend
npx http-server -p 5500
```

`js/modules/api.js` usa el mismo origen de la página; solo si se abre desde un servidor
estático aparte (puertos 5500, 5501, 3000, 27580) apunta a `http://localhost:5191`.

### Con Docker

```bash
cd Codigo
cp .env.example .env              # completar POSTGRES_PASSWORD y JWT_KEY (y SMTP si se quiere correo)
docker compose up -d --build      # -> http://localhost:8080
docker compose --profile demo run --rm demo   # opcional: carga los datos de demostración
```

| Contenedor | Qué hace |
|---|---|
| `web` | nginx: sirve el frontend y reenvía `/api` a la API (único puerto expuesto, `PUERTO_WEB`) |
| `api` | .NET 8; aplica la migración al arrancar; salud en `/salud` |
| `db`  | PostgreSQL 17 con volumen `skyhelp-pgdata`; solo escucha en `127.0.0.1:PUERTO_DB` |
| `demo` | perfil opcional que ejecuta `Herramientas/DatosDemo.sql` |

IP real de los usuarios: nginx acepta `CF-Connecting-IP` solo si la conexión viene de Cloudflare
y se la pasa a la API, que solo confía en la red interna de Docker (`SUBRED_DOCKER`).

### En la nube (Supabase + Render + Vercel)

Base de datos en Supabase, API en Render (`render.yaml`) y frontend en Vercel
(`Codigo/Frontend/vercel.json`). Guía paso a paso: [`docs/DESPLIEGUE.md`](docs/DESPLIEGUE.md).

## Arquitectura

- **Backend**: capa `Services/` (con sus `DTOs/`) solo donde ya existía lógica de negocio que lo justificaba (Auditorías, Reportes, Estadísticas, Pedidos); el resto de controladores llama a `Repositories/` directamente. `Authorization/` define los roles canónicos (`RoleNames`) y el mapeo desde los nombres de rol en base de datos. `Context/InyeccionDependencias.cs` centraliza el registro de dependencias.
- **Frontend**: una única página (`index.html`) más una clase `AplicacionSkyHelp` (definida en `js/modules/core.js`) que cada módulo en `js/modules/` extiende con los métodos de su dominio (tickets, usuarios, domiciliarios, etc.). No hay chat/mensajería en el sistema — decisión de producto explícita.
- **Roles**: Administrador, Técnico, Domiciliario, Usuario (cliente). Solo un Administrador puede asignar roles distintos de Usuario.

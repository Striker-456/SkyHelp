# Despliegue: Supabase + Render + Vercel

```
Usuario ──► Vercel (frontend estático) ──► Render (API .NET en Docker) ──► Supabase (PostgreSQL)
            https://<proyecto>.vercel.app   https://skyhelp-api.onrender.com   Session pooler :5432
```

- El navegador llama **directo** a la API en Render (CORS); así la API ve la IP real del usuario
  (Render tiene Cloudflare delante y la entrega en `CF-Connecting-IP`).
- La API crea las tablas sola al arrancar (migración `InitialCreate`) y **cierra la API REST
  pública de Supabase** sobre esas tablas (RLS + sin permisos para `anon`/`authenticated`).
- Hacerlo en este orden: **1. Supabase → 2. Render → 3. Vercel → 4. volver a Render**.

---

## 1. Supabase (base de datos)

1. <https://supabase.com> → **New project**.
   - Región: **West US (Oregon)** (la misma zona que Render `oregon` en `render.yaml`, menos latencia).
   - Guardar la **contraseña de la base**. Evitar `;` y comillas en ella.
2. **Database → Extensions**: verificar que **citext** esté disponible (la migración la activa sola;
   si falla al arrancar, activarla aquí a mano).
3. Botón **Connect** (arriba) → pestaña **Session pooler** (no "Direct connection": es IPv6 y Render
   no llega). Copiar host, puerto (5432), base y usuario (`postgres.<ref-del-proyecto>`).
4. Armar la cadena en formato **Npgsql** (la que usa .NET; *no* la URI `postgresql://…`):

   ```
   Host=aws-0-us-east-1.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.abcdefghijklmnop;Password=TU_CLAVE;SSL Mode=Require;Maximum Pool Size=10
   ```

   `Maximum Pool Size=10`: el plan gratis tiene pocas conexiones en el pooler.

> No hace falta crear tablas a mano ni usar la clave `anon` de Supabase: SkyHelp no usa la API
> REST de Supabase, todo pasa por el backend.

## 2. Render (API)

1. Subir el código a GitHub (la rama que se vaya a desplegar debe tener `render.yaml`).
2. <https://dashboard.render.com> → **New → Blueprint** → elegir el repositorio y la rama.
   Render lee `render.yaml` y crea el servicio **skyhelp-api** (Docker, plan free, región oregon,
   salud en `/salud`, `Jwt__Key` aleatoria generada por Render).
3. Completar las variables que pide (las demás ya vienen en el blueprint):

   | Variable | Valor |
   |---|---|
   | `ConnectionStrings__SQL` | la cadena del paso 1.4 |
   | `Cors__OrigenesPermitidos__0` | URL de Vercel, p. ej. `https://skyhelp.vercel.app` (si aún no existe, poner una provisional y cambiarla en el paso 4) |
   | `Email__UrlBaseFrontend` | la misma URL de Vercel (enlace del correo de recuperación) |
   | `Email__BrevoApiKey` | clave de la API de Brevo (ver "Correo" abajo) |
   | `Email__RemitenteCorreo` | correo remitente, **verificado en Brevo** (p. ej. tu Gmail) |
   | `Email__Host`, `Email__Usuario`, `Email__Contrasena` | dejarlos **vacíos** (SMTP no funciona en el plan gratis) |

   **Correo (recuperación de contraseña).** Render en plan gratis bloquea los puertos SMTP
   (25, 465, 587): con Gmail por SMTP el correo nunca sale. Por eso se envía por la API HTTPS
   de [Brevo](https://www.brevo.com) (gratis, 300 correos/día):
   1. Crear cuenta en Brevo.
   2. **Senders, Domains & Dedicated IPs → Senders → Add a sender**: poner el correo remitente
      y confirmarlo desde el enlace que llega a ese buzón.
   3. **SMTP & API → API Keys → Generate a new API key** → copiarla en `Email__BrevoApiKey`.
   4. Si Brevo responde *"unrecognised IP address"* (aparece en SkyHelp → Logs), desactivar
      **Security → Authorised IPs** (las IP de salida de Render cambian).

   Si `Email__BrevoApiKey` está vacía se usa SMTP (`Email__Host`…); útil en local o con un plan
   de pago de Render.

4. Esperar el primer deploy (compila la imagen: ~5 min). En **Logs** debe verse
   `Applying migration '…_InitialCreate'` y luego `Now listening`.
5. Probar: `https://skyhelp-api.onrender.com/salud` → `{"estado":"ok"}`.

Plan gratis: el servicio **se duerme tras 15 min sin uso** y la primera petición tarda ~1 min
en despertarlo. Los contadores del límite de solicitudes (429) se reinician al despertar.

## 3. Vercel (frontend)

1. <https://vercel.com> → **Add New → Project** → importar el repositorio
   (o, si ya existe el proyecto, **Settings → General**).
2. Configuración:

   | Campo | Valor |
   |---|---|
   | Root Directory | `Codigo/Frontend` |
   | Framework Preset | **Other** |
   | Build / Output / Install | dejarlos por defecto (los define `vercel.json`) |
   | Variable de entorno `SKYHELP_API_URL` | `https://skyhelp-api.onrender.com` (la URL de Render, sin `/` final) |

3. **Deploy**. El build genera `js/config.js` con la URL de la API; si falta `SKYHELP_API_URL`,
   el build falla con un mensaje que lo indica.
4. Copiar la URL final del proyecto (p. ej. `https://skyhelp.vercel.app`).

## 4. Volver a Render

Si la URL de Vercel no era la que se puso en el paso 2.3: **skyhelp-api → Environment** →
actualizar `Cors__OrigenesPermitidos__0` y `Email__UrlBaseFrontend` → guardar (redespliega solo).

¿Más de un dominio (dominio propio, otra URL de Vercel)? Agregar `Cors__OrigenesPermitidos__1`,
`__2`, … Las URL de *preview* de Vercel cambian en cada rama: agregar solo las que se usen.

## 5. Datos de demostración (opcional)

Desde este equipo, con la cadena del **Session pooler** en formato URI (Supabase → Connect →
Session pooler → URI). PowerShell:

```powershell
$env:PGPASSWORD = "TU_CLAVE"
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" "host=aws-0-us-east-1.pooler.supabase.com port=5432 dbname=postgres user=postgres.abcdefghijklmnop sslmode=require" -f "Codigo\Herramientas\DatosDemo.sql"
Remove-Item Env:PGPASSWORD
```

Cuentas de demo: `admin@demo.skyhelp.co`, `tecnico@…`, `domiciliario@…`, `cliente@…`,
contraseña `SkyHelp#2026`. **Cambiarlas o no cargar el demo** si el sitio va a ser público.

## 6. Verificación

1. Abrir la URL de Vercel e iniciar sesión.
2. Como administrador → **Logs**: las peticiones deben mostrar la **IP pública real** del usuario
   (no una IP `10.x`/`172.x`). Si aparece una IP privada, revisar que
   `Seguridad__ConfiarEnRedesPrivadas=true` esté en Render.
3. **Reportes** → exportar PDF/Excel (confirma CORS y descargas).
4. Recuperar contraseña → debe llegar el correo con enlace a la URL de Vercel.
5. Supabase → **Table Editor**: las tablas aparecen con el aviso *RLS enabled* (correcto: la API
   REST pública queda cerrada; el backend no se ve afectado).

## Problemas frecuentes

| Síntoma | Causa / solución |
|---|---|
| Render: `Network is unreachable` / timeout al conectar | Se usó "Direct connection" (IPv6). Usar **Session pooler**. |
| Render: `password authentication failed` | Usuario debe ser `postgres.<ref>` (con el ref), no `postgres`. |
| Render: `Format of the initialization string…` | Se pegó la URI `postgresql://…`; usar el formato `Host=…;Port=…` |
| Navegador: error CORS | `Cors__OrigenesPermitidos__0` no coincide exactamente con la URL de Vercel (https, sin `/` final). |
| Login funciona pero tarda ~1 min | Render free estaba dormido; normal en el plan gratis. |
| Supabase pausó el proyecto | En el plan gratis se pausa tras 7 días sin actividad; reanudarlo desde el panel. |
| No llega el correo de recuperación | SkyHelp → **Logs**, nivel Error: "No se pudo enviar el correo…" muestra la causa. Con SMTP en Render free es un timeout (puertos bloqueados): usar Brevo. Con Brevo: clave inválida (401), remitente sin verificar o IP no autorizada. Revisar también la carpeta de spam. |

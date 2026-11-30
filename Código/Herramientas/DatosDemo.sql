-- =====================================================================================
--  SkyHelp - datos de demostración para PostgreSQL
--
--  Llena la base con un año de actividad simulada: ~260 usuarios (administradores,
--  técnicos, domiciliarios y clientes), ~1500 tickets con su avance por etapas,
--  diagnósticos, entregas a domicilio y el historial de auditoría.
--
--  Uso (desde la carpeta Código/Herramientas):
--      psql -h localhost -p 5433 -U postgres -d skyhelp -f DatosDemo.sql
--
--  Se puede ejecutar varias veces: primero borra los datos de demo anteriores
--  (todo lo que pertenece a correos @demo.skyhelp.co) y no toca ningún otro dato.
--
--  Cuentas de demo (contraseña de todas: SkyHelp#2026)
--      admin@demo.skyhelp.co          Administrador
--      tecnico@demo.skyhelp.co        Técnico
--      domiciliario@demo.skyhelp.co   Domiciliario
--      cliente@demo.skyhelp.co        Cliente
-- =====================================================================================
\set ON_ERROR_STOP on
\encoding UTF8
SET client_min_messages = warning;
BEGIN;

-- ------------------------------------------------------------------ limpieza de demo previo
CREATE TEMP TABLE demo_previo ON COMMIT DROP AS
    SELECT "IdUsuario" AS id FROM "Usuarios" WHERE "Correo" LIKE '%@demo.skyhelp.co';
CREATE TEMP TABLE demo_tec ON COMMIT DROP AS
    SELECT "IdTecnico" AS id FROM "Tecnicos" WHERE "IdUsuario" IN (SELECT id FROM demo_previo);
CREATE TEMP TABLE demo_dom ON COMMIT DROP AS
    SELECT "IdDomiciliario" AS id FROM "Domiciliarios" WHERE "IDUsuario" IN (SELECT id FROM demo_previo);

DELETE FROM "Auditoria"  WHERE "IDUsuario" IN (SELECT id FROM demo_previo);
DELETE FROM "Reportes"   WHERE "IdUsuario" IN (SELECT id FROM demo_previo);
DELETE FROM "Pedidos"    WHERE "IdUsuario" IN (SELECT id FROM demo_previo) OR "IdDomiciliario" IN (SELECT id FROM demo_dom);
DELETE FROM "ProgresoTickets" WHERE "IdTicket" IN (SELECT "IdTicket" FROM "Tickets" WHERE "IdUsuario" IN (SELECT id FROM demo_previo));
UPDATE "ProgresoTickets" SET "IdTecnico" = NULL WHERE "IdTecnico" IN (SELECT id FROM demo_tec);
DELETE FROM "Tickets"    WHERE "IdUsuario" IN (SELECT id FROM demo_previo);
UPDATE "Tickets" SET "IdTecnico" = NULL      WHERE "IdTecnico" IN (SELECT id FROM demo_tec);
UPDATE "Tickets" SET "IdDomiciliario" = NULL WHERE "IdDomiciliario" IN (SELECT id FROM demo_dom);
DELETE FROM "Tecnicos"      WHERE "IdTecnico" IN (SELECT id FROM demo_tec);
DELETE FROM "Domiciliarios" WHERE "IdDomiciliario" IN (SELECT id FROM demo_dom);
DELETE FROM "PasswordResetTokens" WHERE "IdUsuario" IN (SELECT id FROM demo_previo);
DELETE FROM "Usuarios"      WHERE "IdUsuario" IN (SELECT id FROM demo_previo);

-- La numeración de tickets y pedidos continúa desde el último número existente.
SELECT setval(pg_get_serial_sequence('"Tickets"', 'NumeroTicket'), coalesce((SELECT max("NumeroTicket") FROM "Tickets"), 0) + 1, false) AS siguiente_ticket;
SELECT setval(pg_get_serial_sequence('"Pedidos"', 'NumeroPedido'), coalesce((SELECT max("NumeroPedido") FROM "Pedidos"), 0) + 1, false) AS siguiente_pedido;

-- Resultados repetibles: misma semilla, mismos datos.
SELECT setseed(0.2026) \gset

-- ------------------------------------------------------------------ catálogos de texto
CREATE TEMP TABLE cat (k text PRIMARY KEY, v text[]) ON COMMIT DROP;
INSERT INTO cat VALUES
('nombre', ARRAY['Andrés','Camila','Juan','Valentina','Santiago','Daniela','Sebastián','Mariana','Mateo','Laura',
                 'Nicolás','Sofía','Felipe','Isabella','Carlos','Natalia','Diego','Paula','Alejandro','Juliana',
                 'David','Gabriela','Miguel','Carolina','Jorge','Manuela','Luis','Ana María','Óscar','Catalina',
                 'Ricardo','Lorena','Esteban','Sara','Fernando','Ximena','Julián','Diana','Tomás','Verónica',
                 'Héctor','Paola','Samuel','Angélica','Martín','Luisa','Cristian','Melissa','Iván','Marcela']),
('apellido', ARRAY['García','Rodríguez','Martínez','López','González','Hernández','Pérez','Sánchez','Ramírez','Torres',
                   'Flórez','Rivera','Gómez','Díaz','Moreno','Muñoz','Rojas','Vargas','Castro','Ortiz',
                   'Jiménez','Suárez','Romero','Restrepo','Álvarez','Mejía','Cárdenas','Ospina','Quintero','Salazar',
                   'Arango','Zapata','Giraldo','Cardona','Valencia','Montoya','Herrera','Patiño','Ríos','Velásquez']),
('eq_portatil', ARRAY['Dell Latitude 5420','Dell Inspiron 15 3520','HP ProBook 450 G9','HP EliteBook 840 G8','HP Pavilion 15',
                       'Lenovo ThinkPad T14','Lenovo IdeaPad 3','Asus VivoBook 15','Asus TUF Gaming F15','Acer Aspire 5',
                       'Acer Nitro 5','MacBook Air M2','MacBook Pro 14 M3','Samsung Galaxy Book3','Microsoft Surface Pro 9']),
('eq_escritorio', ARRAY['Dell OptiPlex 7090','Lenovo ThinkCentre M70q','HP ProDesk 400 G7','iMac 24 M1',
                        'PC de escritorio ensamblado','PC gamer Ryzen 5 + RTX 3060','Servidor Dell PowerEdge T150']),
('eq_impresora', ARRAY['HP LaserJet Pro M404','Epson EcoTank L3250','Impresora Brother DCP-T520W','Canon PIXMA G3110','HP Smart Tank 515']),
('eq_red', ARRAY['Router TP-Link Archer C6','Router Huawei HG8145V5','Mesh Tenda Nova MW6','Switch TP-Link 8 puertos']),
('eq_tablet', ARRAY['Tablet Samsung Galaxy Tab S6 Lite','iPad 9.ª generación','Lenovo Tab M10']),
('direccion', ARRAY['Calle 26 # 68C-61, Bogotá','Carrera 7 # 72-41, Bogotá','Calle 100 # 19-54, Bogotá','Av. Boyacá # 64-20, Bogotá',
                    'Carrera 15 # 93-60, Bogotá','Calle 53 # 24-12, Bogotá','Carrera 30 # 45-03, Bogotá','Calle 145 # 12-80, Bogotá',
                    'Carrera 43A # 1-50, Medellín','Calle 10 # 32-115, Medellín','Carrera 70 # 44-21, Medellín',
                    'Av. 6N # 23-45, Cali','Calle 5 # 66-12, Cali','Carrera 53 # 80-140, Barranquilla',
                    'Calle 34 # 22-10, Bucaramanga','Carrera 23 # 64-15, Manizales','Calle 19 # 8-34, Pereira',
                    'Av. Santander # 45-12, Cartagena','Carrera 9 # 11-20, Chía','Calle 3 # 4-56, Zipaquirá']),
('observacion_pedido', ARRAY['Entregar en portería','Llamar antes de llegar','Oficina 402, preguntar por recepción',
                             'Horario de entrega: 8 a.m. a 5 p.m.','Casa esquinera de rejas negras','Edificio con citófono, apto 301',
                             'Entregar únicamente al titular','Conjunto residencial, torre 2','Sin observaciones']),
('ip', ARRAY['181.49.','190.85.','186.29.','201.244.','152.200.','191.95.','179.32.','186.84.']);

CREATE FUNCTION pg_temp.al(p text) RETURNS text LANGUAGE sql VOLATILE AS
$f$ SELECT v[1 + floor(random() * array_length(v, 1))::int] FROM cat WHERE k = p $f$;

-- IP pública de cliente (prefijos de operadores colombianos), como la que llega en CF-Connecting-IP.
CREATE FUNCTION pg_temp.ip() RETURNS text LANGUAGE sql VOLATILE AS
$f$ SELECT pg_temp.al('ip') || (1 + floor(random() * 250))::text || '.' || (1 + floor(random() * 250))::text $f$;

-- Problemas típicos con su diagnóstico coherente.
CREATE TEMP TABLE problemas (n serial, grupos text, descripcion text, falla text, diagnostico text, pruebas text, recomendacion text) ON COMMIT DROP;
INSERT INTO problemas (grupos, descripcion, falla, diagnostico, pruebas, recomendacion) VALUES
('portatil,escritorio', 'El equipo no enciende, no muestra ninguna luz al presionar el botón de encendido.',
 'Fuente de poder averiada', 'La fuente de alimentación no entrega voltaje; se reemplaza por una compatible.',
 'Medición de voltajes con multímetro, prueba con fuente de reemplazo', 'Conectar el equipo a un regulador o UPS.'),
('portatil,escritorio', 'El computador está muy lento y tarda varios minutos en arrancar.',
 'Disco duro mecánico con sectores dañados', 'El disco presenta sectores reasignados; se migra el sistema a un SSD de 480 GB.',
 'Análisis SMART, CrystalDiskInfo, prueba de arranque', 'Realizar copias de seguridad periódicas.'),
('portatil', 'La pantalla muestra rayas de colores y parpadea constantemente.',
 'Cable flex de pantalla deteriorado', 'El cable flex presenta desgaste en la bisagra; se reemplaza.',
 'Prueba con monitor externo, revisión de bisagras', 'Evitar abrir la tapa con una sola mano desde la esquina.'),
('portatil', 'El portátil se apaga solo después de unos minutos de uso.',
 'Sobrecalentamiento por ventilador obstruido', 'Ventilador con acumulación de polvo y pasta térmica seca; se hace mantenimiento.',
 'Monitoreo de temperaturas con HWMonitor, prueba de estrés de 30 min', 'Usar el equipo sobre superficies duras y ventiladas.'),
('portatil,escritorio', 'No se conecta a la red WiFi, aparece como sin internet.',
 'Controlador de red corrupto', 'El controlador de la tarjeta inalámbrica estaba dañado; se reinstala la versión del fabricante.',
 'Prueba de conexión a 2.4 y 5 GHz, test de velocidad', 'Mantener Windows Update activo.'),
('impresora', 'La impresora no toma el papel y muestra error de atasco.',
 'Rodillo de alimentación desgastado', 'El rodillo perdió adherencia; se limpia y reemplaza el kit de alimentación.',
 'Impresión de 50 páginas de prueba', 'Usar papel de 75 g y no sobrecargar la bandeja.'),
('portatil,escritorio', 'Aparece pantalla azul con el error CRITICAL_PROCESS_DIED.',
 'Archivos del sistema dañados', 'Se reparan archivos con SFC y DISM; se actualiza el BIOS.',
 'Pruebas de memoria con MemTest86, reinicios consecutivos', 'No apagar el equipo durante actualizaciones.'),
('portatil', 'El teclado del portátil no responde en varias teclas.',
 'Teclado con daño por derrame de líquido', 'Se detecta corrosión en la membrana; se reemplaza el teclado completo.',
 'Prueba de todas las teclas con Keyboard Tester', 'Mantener bebidas lejos del equipo.'),
('portatil,tablet', 'La batería no carga y el equipo solo funciona conectado.',
 'Batería agotada (desgaste del 78%)', 'La batería superó su vida útil; se instala una batería nueva original.',
 'Reporte de batería powercfg, ciclo completo de carga', 'Evitar dejar el equipo al 100% conectado todo el tiempo.'),
('portatil,escritorio', 'El equipo tiene virus, salen ventanas de publicidad y el navegador cambia de página.',
 'Infección por adware y extensiones maliciosas', 'Se eliminan programas no deseados y extensiones; se instala antivirus.',
 'Escaneo completo con Malwarebytes y Defender', 'No descargar programas de sitios no oficiales.'),
('portatil,escritorio', 'No reconoce los dispositivos USB conectados.',
 'Puertos USB con pines doblados', 'Dos puertos tenían pines dañados; se reemplaza el módulo USB.',
 'Prueba con memoria USB, mouse y disco externo', 'Conectar los dispositivos con cuidado y en línea recta.'),
('escritorio', 'El monitor no da imagen aunque el computador enciende.',
 'Memoria RAM mal asentada', 'El módulo de RAM tenía contactos sucios; se limpian y se reinstalan.',
 'Prueba de arranque con cada módulo por separado', 'Realizar mantenimiento preventivo cada seis meses.'),
('portatil,escritorio', 'Necesito instalar Office y configurar el correo corporativo.',
 'Sin falla de hardware (solicitud de software)', 'Se instala Microsoft 365 y se configura Outlook con la cuenta corporativa.',
 'Envío y recepción de correos de prueba', 'Activar la autenticación en dos pasos.'),
('portatil,escritorio', 'Se escucha un ruido fuerte dentro del equipo al encender.',
 'Ventilador del procesador con rodamiento dañado', 'El ventilador del disipador presenta juego en el eje; se reemplaza.',
 'Prueba de ruido y temperatura en reposo y carga', 'Limpiar el polvo de las rejillas cada tres meses.'),
('portatil', 'El touchpad no funciona y el cursor se mueve solo.',
 'Touchpad con falla de controlador y sensor descalibrado', 'Se actualiza el controlador y se recalibra el touchpad.',
 'Prueba de gestos y precisión', 'Mantener el touchpad limpio y seco.'),
('portatil,escritorio,tablet', 'Perdí archivos importantes al formatear la memoria USB por error.',
 'Formateo accidental de la unidad', 'Se recuperan los archivos con herramientas de recuperación de datos.',
 'Verificación de integridad de los archivos recuperados', 'Mantener copias de seguridad en la nube.'),
('red', 'El router se reinicia solo y se pierde la conexión cada rato.',
 'Firmware desactualizado y adaptador de corriente defectuoso', 'Se actualiza el firmware y se cambia el adaptador de corriente.',
 'Prueba de estabilidad de conexión por 2 horas', 'Ubicar el router en un lugar ventilado.'),
('impresora', 'La impresora imprime con manchas y las hojas salen rayadas.',
 'Cabezal de impresión obstruido', 'Se realiza limpieza profunda del cabezal y purga de tinta.',
 'Patrón de inyectores y página de prueba de color', 'Imprimir al menos una página por semana.'),
('portatil,escritorio', 'El sonido no funciona, no se escucha nada por los parlantes.',
 'Controlador de audio deshabilitado', 'El servicio de audio estaba detenido; se reinstala el controlador Realtek.',
 'Prueba de audio con parlantes y audífonos', 'No desinstalar controladores sin asesoría.'),
('portatil,escritorio', 'Quiero aumentar la memoria RAM y cambiar el disco a SSD.',
 'Sin falla (mejora de hardware)', 'Se instalan 16 GB de RAM y un SSD NVMe de 1 TB; se clona el sistema.',
 'Benchmark de disco y memoria, arranque en frío', 'Mantener al menos 20% de espacio libre en el disco.');

-- ------------------------------------------------------------------ usuarios
CREATE TEMP TABLE du ON COMMIT DROP AS
SELECT n, gen_random_uuid() AS id,
       CASE WHEN n <= 3 THEN 'admin' WHEN n <= 21 THEN 'tec' WHEN n <= 31 THEN 'dom' ELSE 'cli' END AS tipo,
       pg_temp.al('nombre') AS nombre, pg_temp.al('apellido') AS ape1, pg_temp.al('apellido') AS ape2,
       '3' || (0 + floor(random() * 3))::int::text || (floor(random() * 10))::int::text || lpad(floor(random() * 10000000)::int::text, 7, '0') AS telefono,
       random() AS azar_estado, random() AS azar_fecha
FROM generate_series(1, 261) AS n;

ALTER TABLE du ADD COLUMN correo text, ADD COLUMN creado timestamp, ADD COLUMN estado text DEFAULT 'Activo', ADD COLUMN eliminado timestamp;

-- Fechas de alta: el personal desde finales de 2025; los clientes a lo largo del año.
UPDATE du SET creado = date_trunc('minute', CASE tipo
    WHEN 'admin' THEN timestamp '2025-11-03 08:00' + azar_fecha * interval '10 days'
    WHEN 'tec'   THEN timestamp '2025-11-10 08:00' + azar_fecha * interval '110 days'
    WHEN 'dom'   THEN timestamp '2025-11-10 08:00' + azar_fecha * interval '150 days'
    ELSE              timestamp '2025-11-20 08:00' + power(azar_fecha, 1.3) * (localtimestamp - interval '5 days' - timestamp '2025-11-20 08:00')
END);

-- Correos únicos a partir del nombre.
WITH base AS (
    SELECT n, translate(lower(split_part(nombre, ' ', 1) || '.' || ape1), 'áéíóúüñ', 'aeiouun') AS b FROM du
), num AS (
    SELECT n, b, row_number() OVER (PARTITION BY b ORDER BY n) AS k FROM base
)
UPDATE du SET correo = num.b || CASE WHEN num.k > 1 THEN num.k::text ELSE '' END || '@demo.skyhelp.co'
FROM num WHERE num.n = du.n;

-- Cuentas fijas para la demostración.
UPDATE du SET correo = 'admin@demo.skyhelp.co',        nombre = 'Laura',   ape1 = 'Gómez',  ape2 = 'Restrepo', creado = '2025-11-01 08:00' WHERE n = 1;
UPDATE du SET correo = 'tecnico@demo.skyhelp.co',      nombre = 'Andrés',  ape1 = 'Torres', ape2 = 'Mejía',    creado = '2025-11-05 09:00' WHERE n = 4;
UPDATE du SET correo = 'domiciliario@demo.skyhelp.co', nombre = 'Kevin',   ape1 = 'Ospina', ape2 = 'Ríos',     creado = '2025-11-05 09:30' WHERE n = 22;
UPDATE du SET correo = 'cliente@demo.skyhelp.co',      nombre = 'Mariana', ape1 = 'López',  ape2 = 'Castro',   creado = '2025-11-20 10:00' WHERE n = 32;

-- Algunos clientes inactivos y algunos eliminados (para la pestaña "Eliminados").
UPDATE du SET estado = 'Inactivo' WHERE tipo = 'cli' AND n > 32 AND azar_estado < 0.04;
UPDATE du SET eliminado = date_trunc('minute', localtimestamp - (1 + random() * 40) * interval '1 day')
 WHERE tipo = 'cli' AND n > 32 AND azar_estado BETWEEN 0.04 AND 0.075;
UPDATE du SET estado = 'Inactivo' WHERE tipo = 'tec' AND n = 21;

INSERT INTO "Usuarios" ("IdUsuario", "IdRol", "NombreUsuarios", "NombreCompleto", "Correo", "Contrasena", "EstadoCuenta", "Telefono", "FechaEliminacion")
SELECT id,
       CASE tipo WHEN 'admin' THEN '11111111-1111-1111-1111-111111111111'::uuid
                 WHEN 'tec'   THEN '22222222-2222-2222-2222-222222222222'::uuid
                 WHEN 'dom'   THEN '33333333-3333-3333-3333-333333333333'::uuid
                 ELSE              '44444444-4444-4444-4444-444444444444'::uuid END,
       split_part(correo, '@', 1),
       nombre || ' ' || ape1 || ' ' || ape2,
       correo,
       '$2a$11$mp99hOYiGUQYaPttv7JIGu51ERYT8vK6VMpXuxXY5p9Lxq0cy/ZUO',   -- SkyHelp#2026
       estado, telefono, eliminado
FROM du ORDER BY n;

-- Técnicos y domiciliarios
CREATE TEMP TABLE dtec ON COMMIT DROP AS
    SELECT gen_random_uuid() AS id_tec, du.* FROM du WHERE tipo = 'tec';
INSERT INTO "Tecnicos" ("IdTecnico", "IdUsuario", "FechaRegistro")
    SELECT id_tec, id, creado FROM dtec;

CREATE TEMP TABLE ddom ON COMMIT DROP AS
    SELECT gen_random_uuid() AS id_dom, du.* FROM du WHERE tipo = 'dom';
INSERT INTO "Domiciliarios" ("IdDomiciliario", "NombreCompleto", "Telefono", "Email", "EstadoActividad", "IDUsuario")
    SELECT id_dom, left(nombre || ' ' || ape1 || ' ' || ape2, 50), telefono, correo,
           CASE WHEN n IN (30, 31) THEN 'Inactivo' ELSE 'Activo' END, id
    FROM ddom;

-- ------------------------------------------------------------------ auditoría (helper)
CREATE FUNCTION pg_temp.aud(actor uuid, tipo text, tabla text, reg uuid, descr text, fecha timestamp) RETURNS int
LANGUAGE sql VOLATILE AS $f$
    INSERT INTO "Auditoria" ("IDLog", "IDUsuario", "TipoEvento", "TablaAfectada", "IDRegistro", "Descripcion", "FechaEvento", "DireccionIp")
    VALUES (gen_random_uuid(), actor, tipo, tabla, reg, left(descr, 300), fecha, pg_temp.ip())
    RETURNING 1
$f$;

-- Alta de usuarios, técnicos, inactivaciones y eliminaciones.
SELECT sum(pg_temp.aud((SELECT id FROM du WHERE n = 1), 'Crear', 'Usuarios', id,
                   'Se creó el usuario ' || correo || '.', creado)) AS auditoria_usuarios
FROM du WHERE n > 1;
SELECT sum(pg_temp.aud((SELECT id FROM du WHERE n = 1), 'Crear', 'Técnicos', id_tec,
                   'Se registró el técnico ' || nombre || ' ' || ape1 || '.', creado + interval '5 minutes')) AS auditoria_tecnicos
FROM dtec;
SELECT sum(pg_temp.aud((SELECT id FROM du WHERE n = 1), 'Actualizar', 'Usuarios', id,
                   'Se cambió el estado de ' || correo || ' a Inactivo.', localtimestamp - (2 + random() * 60) * interval '1 day')) AS auditoria_inactivos
FROM du WHERE estado = 'Inactivo';
SELECT sum(pg_temp.aud((SELECT id FROM du WHERE n = 1), 'Eliminar', 'Usuarios', id,
                   'Se eliminó el usuario ' || correo || '.', eliminado)) AS auditoria_eliminados
FROM du WHERE eliminado IS NOT NULL;

-- ------------------------------------------------------------------ tickets
DO $$
DECLARE
    v_now   timestamp := date_trunc('minute', localtimestamp);
    etapas  text[] := ARRAY['Ticket recibido','Equipo recibido','Diagnóstico iniciado','Inspección del equipo',
                            'Identificación de la falla','Pruebas de funcionamiento','Diagnóstico finalizado',
                            'En reparación','Reparación finalizada','Servicio finalizado'];
    e_abierto uuid := '66666666-6666-6666-6666-666666666666';
    e_pend    uuid := '77777777-7777-7777-7777-777777777777';
    e_prep    uuid := '88888888-8888-8888-8888-888888888888';
    e_ruta    uuid := '99999999-9999-9999-9999-999999999999';
    e_res     uuid := 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa';
    admins       uuid[] := ARRAY(SELECT id FROM du WHERE tipo = 'admin' ORDER BY n);
    cliente_fijo uuid := (SELECT id FROM du WHERE n = 32);
    tecnico_fijo uuid := (SELECT id_tec FROM dtec WHERE n = 4);
    dom_fijo     uuid := (SELECT id_dom FROM ddom WHERE n = 22);
    f       record;
    p       record;
    t_user  record;
    v_cli   uuid;
    v_tec   uuid;
    v_tec_usr uuid;
    v_dom   uuid;
    v_dom_usr uuid;
    v_ticket uuid;
    v_num   int;
    v_pedido uuid;
    v_num_ped int;
    v_estado uuid;
    v_idx   int;
    v_edad  double precision;
    r       double precision;
    v_prio  text;
    v_dir   text;
    v_cierre timestamp;
    v_fin   timestamp;
    v_t     timestamp;
    v_diag  timestamp;
    i       int;
BEGIN
    FOR f IN
        -- Más tickets en los meses recientes (el negocio va creciendo), en horario laboral.
        SELECT ts FROM (
            SELECT date_trunc('day', v_now - power(random(), 1.35) * interval '360 days')
                   + interval '7 hours' + random() * interval '12 hours' AS ts
            FROM generate_series(1, 1500)
        ) x WHERE ts < v_now - interval '20 minutes'
        ORDER BY ts
    LOOP
        -- Cliente: alguien que ya existía y no estaba eliminado en esa fecha.
        IF random() < 0.025 THEN
            v_cli := cliente_fijo;
        ELSE
            SELECT id INTO v_cli FROM du
             WHERE tipo = 'cli' AND creado < f.ts AND (eliminado IS NULL OR eliminado > f.ts + interval '2 days')
             ORDER BY random() LIMIT 1;
        END IF;
        CONTINUE WHEN v_cli IS NULL;

        v_edad := extract(epoch FROM v_now - f.ts) / 86400.0;
        r := random();
        -- Estado según la antigüedad del ticket.
        IF v_edad < 3 THEN
            v_estado := CASE WHEN r < 0.5 THEN e_abierto WHEN r < 0.8 THEN e_pend ELSE e_prep END;
        ELSIF v_edad < 7 THEN
            v_estado := CASE WHEN r < 0.08 THEN e_abierto WHEN r < 0.3 THEN e_pend WHEN r < 0.62 THEN e_prep
                             WHEN r < 0.78 THEN e_ruta ELSE e_res END;
        ELSIF v_edad < 21 THEN
            v_estado := CASE WHEN r < 0.06 THEN e_pend WHEN r < 0.22 THEN e_prep WHEN r < 0.32 THEN e_ruta ELSE e_res END;
        ELSE
            v_estado := CASE WHEN r < 0.015 THEN e_pend WHEN r < 0.035 THEN e_prep ELSE e_res END;
        END IF;

        v_idx := CASE v_estado
                    WHEN e_abierto THEN 0
                    WHEN e_pend    THEN 1 + floor(random() * 2)::int        -- 1..2
                    WHEN e_prep    THEN 3 + floor(random() * 5)::int        -- 3..7
                    WHEN e_ruta    THEN 8
                    ELSE 9 END;

        SELECT * INTO p FROM problemas ORDER BY random() LIMIT 1;
        r := random();
        v_prio := CASE WHEN r < 0.25 THEN 'Baja' WHEN r < 0.65 THEN 'Media' WHEN r < 0.9 THEN 'Alta' ELSE 'Crítica' END;
        v_dir  := CASE WHEN random() < 0.45 THEN pg_temp.al('direccion') END;

        -- Técnico asignado (el técnico de demo atiende una parte visible de los casos).
        v_tec := NULL; v_tec_usr := NULL;
        IF v_idx > 0 THEN
            IF random() < 0.12 THEN
                v_tec := tecnico_fijo;
            ELSE
                SELECT id_tec INTO v_tec FROM dtec WHERE creado < f.ts AND (estado = 'Activo' OR f.ts < v_now - interval '60 days')
                 ORDER BY random() LIMIT 1;
            END IF;
            SELECT id INTO v_tec_usr FROM dtec WHERE id_tec = v_tec;
        END IF;

        -- Fechas: cierre para resueltos; para el resto, hasta dónde ha avanzado.
        v_cierre := NULL;
        IF v_estado = e_res THEN
            v_cierre := f.ts + least((3 + random() * random() * 160), greatest(v_edad * 24 - 1, 1)) * interval '1 hour';
            v_fin := v_cierre;
        ELSE
            v_fin := f.ts + (v_now - f.ts) * (0.4 + random() * 0.55);
        END IF;
        v_diag := CASE WHEN v_idx >= 6 THEN f.ts + (v_fin - f.ts) * (6.0 / greatest(v_idx, 1)) END;

        -- Domiciliario: solo para tickets con dirección que ya salieron a ruta.
        v_dom := NULL; v_dom_usr := NULL;
        IF v_dir IS NOT NULL AND v_idx >= 8 THEN
            IF random() < 0.15 THEN v_dom := dom_fijo;
            ELSE SELECT id_dom INTO v_dom FROM ddom WHERE n NOT IN (30, 31) AND creado < f.ts ORDER BY random() LIMIT 1;
            END IF;
            SELECT id INTO v_dom_usr FROM ddom WHERE id_dom = v_dom;
        END IF;

        v_ticket := gen_random_uuid();
        INSERT INTO "Tickets" ("IdTicket", "Descripcion", "Categoria", "Prioridad", "FechaCreacion", "FechaCierre",
                               "Diagnostico", "FechaDiagnostico", "FallaEncontrada", "PruebasRealizadas",
                               "Observaciones", "Recomendaciones", "DireccionEntrega",
                               "IdEstado", "IdUsuario", "IdDomiciliario", "IdTecnico")
        VALUES (v_ticket, p.descripcion, pg_temp.al('eq_' || (SELECT g[1 + floor(random() * array_length(g, 1))::int] FROM (SELECT string_to_array(p.grupos, ',') AS g) x)), v_prio, f.ts, v_cierre,
                CASE WHEN v_idx >= 6 THEN p.diagnostico END, v_diag,
                CASE WHEN v_idx >= 4 THEN p.falla END,
                CASE WHEN v_idx >= 5 THEN p.pruebas END,
                CASE WHEN v_idx >= 9 THEN 'Equipo entregado al cliente funcionando correctamente.' END,
                CASE WHEN v_idx >= 9 THEN p.recomendacion END,
                v_dir, v_estado, v_cli, v_dom, v_tec)
        RETURNING "NumeroTicket" INTO v_num;

        PERFORM pg_temp.aud(v_cli, 'Crear', 'Tickets', v_ticket, 'Se creó el ticket #' || v_num || '.', f.ts);
        IF v_tec IS NOT NULL THEN
            PERFORM pg_temp.aud(admins[1 + floor(random() * 3)::int], 'Actualizar', 'Tickets', v_ticket,
                                'Ticket #' || v_num || ' asignado a un técnico.', f.ts + interval '15 minutes');
        END IF;

        -- Avance por etapas, repartido entre la creación y la última actualización.
        FOR i IN 0 .. v_idx LOOP
            v_t := CASE WHEN v_idx = 0 THEN f.ts ELSE f.ts + (v_fin - f.ts) * (i::double precision / v_idx) END;
            INSERT INTO "ProgresoTickets" ("IdProgreso", "IdTicket", "Porcentaje", "Etapa", "Descripcion", "FechaRegistro", "IdTecnico")
            VALUES (gen_random_uuid(), v_ticket, round(i * 100.0 / 9)::int, etapas[i + 1],
                    CASE i WHEN 0 THEN 'Solicitud registrada por el cliente.'
                           WHEN 1 THEN 'Equipo recibido en el laboratorio.'
                           WHEN 4 THEN p.falla
                           WHEN 6 THEN p.diagnostico
                           WHEN 9 THEN 'Servicio cerrado.'
                           ELSE NULL END,
                    v_t, CASE WHEN i > 0 THEN v_tec END);
            IF i > 0 AND v_tec_usr IS NOT NULL THEN
                PERFORM pg_temp.aud(v_tec_usr, 'Actualizar', 'Tickets', v_ticket,
                                    'Ticket #' || v_num || ': avance a "' || etapas[i + 1] || '" (' || round(i * 100.0 / 9)::int || '%).', v_t);
            END IF;
        END LOOP;

        -- Pedido de entrega a domicilio.
        IF v_dom IS NOT NULL THEN
            v_pedido := gen_random_uuid();
            v_t := f.ts + (v_fin - f.ts) * (8.0 / 9);
            INSERT INTO "Pedidos" ("IdPedido", "IdUsuario", "IdDomiciliario", "FechaPedido", "DireccionEntrega",
                                   "EstadoPedido", "Observaciones", "IdTicket", "FechaEntrega")
            VALUES (v_pedido, v_cli, v_dom, v_t, v_dir,
                    CASE WHEN v_estado = e_res THEN 'Entregado' ELSE 'Asignado' END,
                    pg_temp.al('observacion_pedido'), v_ticket, v_cierre)
            RETURNING "NumeroPedido" INTO v_num_ped;
            PERFORM pg_temp.aud(coalesce(v_tec_usr, v_cli), 'Actualizar', 'Pedidos', v_pedido,
                                'Pedido #' || v_num_ped || ' asignado para entregar el ticket #' || v_num || '.', v_t);
            IF v_estado = e_res THEN
                PERFORM pg_temp.aud(v_dom_usr, 'Actualizar', 'Pedidos', v_pedido,
                                    'Pedido #' || v_num_ped || ' entregado en ' || v_dir || '.', v_cierre);
            END IF;
        END IF;
    END LOOP;

    -- Inicios y cierres de sesión de los últimos 90 días.
    FOR t_user IN SELECT id, tipo, creado FROM du WHERE estado = 'Activo' AND eliminado IS NULL LOOP
        FOR i IN 1 .. CASE t_user.tipo WHEN 'admin' THEN 40 WHEN 'tec' THEN 30 WHEN 'dom' THEN 20 ELSE 1 + floor(random() * 6)::int END LOOP
            v_t := date_trunc('day', v_now - random() * interval '90 days') + interval '7 hours' + random() * interval '13 hours';
            CONTINUE WHEN v_t < t_user.creado OR v_t > v_now;
            PERFORM pg_temp.aud(t_user.id, 'Inicio de sesión', 'Auth', t_user.id, 'Inicio de sesión exitoso.', v_t);
            IF random() < 0.6 THEN
                PERFORM pg_temp.aud(t_user.id, 'Cierre de sesión', 'Auth', t_user.id, 'Cierre de sesión.',
                                    v_t + (10 + random() * 200) * interval '1 minute');
            END IF;
        END LOOP;
    END LOOP;
END $$;

COMMIT;

-- ------------------------------------------------------------------ resumen
SELECT 'Usuarios' AS tabla, count(*) AS filas FROM "Usuarios"
UNION ALL SELECT 'Técnicos', count(*) FROM "Tecnicos"
UNION ALL SELECT 'Domiciliarios', count(*) FROM "Domiciliarios"
UNION ALL SELECT 'Tickets', count(*) FROM "Tickets"
UNION ALL SELECT 'Avances de tickets', count(*) FROM "ProgresoTickets"
UNION ALL SELECT 'Pedidos', count(*) FROM "Pedidos"
UNION ALL SELECT 'Auditoría', count(*) FROM "Auditoria";

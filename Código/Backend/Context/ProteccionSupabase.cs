using Microsoft.EntityFrameworkCore;

namespace SkyHelp.Context
{
    /// <summary>
    /// Supabase publica automáticamente todas las tablas del esquema "public" en su API REST
    /// (PostgREST) para los roles "anon" y "authenticated". Con la clave pública del proyecto,
    /// cualquiera podría leer Usuarios (con sus hashes de contraseña), Auditoría, etc.
    ///
    /// SkyHelp no usa esa API (todo pasa por el backend), así que al arrancar se cierra:
    ///  - se activa Row Level Security en todas las tablas (sin políticas = nadie lee por la API);
    ///  - se quitan los permisos de anon/authenticated, también para tablas futuras.
    /// El backend no se ve afectado: se conecta como dueño de las tablas, que no está sujeto a RLS.
    /// En un PostgreSQL normal (local, Docker) esos roles no existen y esto no hace nada.
    /// </summary>
    public static class ProteccionSupabase
    {
        private const string Sql = """
            DO $$
            DECLARE t record;
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'anon') THEN
                    RETURN;
                END IF;

                FOR t IN SELECT tablename FROM pg_tables WHERE schemaname = 'public' LOOP
                    EXECUTE format('ALTER TABLE public.%I ENABLE ROW LEVEL SECURITY', t.tablename);
                END LOOP;

                REVOKE ALL ON ALL TABLES IN SCHEMA public FROM anon, authenticated;
                REVOKE ALL ON ALL SEQUENCES IN SCHEMA public FROM anon, authenticated;
                REVOKE ALL ON ALL FUNCTIONS IN SCHEMA public FROM anon, authenticated;
                ALTER DEFAULT PRIVILEGES IN SCHEMA public REVOKE ALL ON TABLES FROM anon, authenticated;
                ALTER DEFAULT PRIVILEGES IN SCHEMA public REVOKE ALL ON SEQUENCES FROM anon, authenticated;
                ALTER DEFAULT PRIVILEGES IN SCHEMA public REVOKE ALL ON FUNCTIONS FROM anon, authenticated;
            END $$;
            """;

        public static void Aplicar(SkyHelpContext db) => db.Database.ExecuteSqlRaw(Sql);
    }
}

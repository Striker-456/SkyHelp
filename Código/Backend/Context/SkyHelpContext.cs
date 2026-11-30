using SkyHelp;
using Microsoft.EntityFrameworkCore;
using SkyHelp.Models;

namespace SkyHelp.Context
{
    public class SkyHelpContext : DbContext
    {
        public SkyHelpContext(DbContextOptions<SkyHelpContext> options) : base(options)
        {
        }

        public DbSet<Usuarios> Usuarios { get; set; }
        public DbSet<Roles> Roles { get; set; }
        public DbSet<Articulos> Articulos { get; set; }
        public DbSet<Auditoria> Auditoria { get; set; }
        public DbSet<Domiciliarios> Domiciliarios { get; set; }
        public DbSet<Reportes> Reportes { get; set; }
        public DbSet<Notificaciones> Notificaciones { get; set; }
        public DbSet<Pedidos> Pedidos { get; set; }
        public DbSet<Estadisticas> Estadisticas { get; set; }
        public DbSet<ExportacionesEstadisticas> ExportacionesEstadisticas { get; set; }
        public DbSet<Tecnicos> Tecnicos { get; set; }
        public DbSet<Tickets> Tickets { get; set; }
        public DbSet<EstadosTicket> EstadosTickets { get; set; }
        public DbSet<Evaluaciones> Evaluaciones { get; set; }
        public DbSet<ProgresoTickets> ProgresoTickets { get; set; }
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }



        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Configuración de la entidad Usuarios

            modelBuilder.Entity<Usuarios>(entity =>
            {
                entity.HasKey(e => e.IdUsuario);
                entity.Property(e => e.IdRol).IsRequired();
                entity.Property(e => e.NombreUsuarios).IsRequired().HasMaxLength(50);
                entity.Property(e => e.NombreCompleto).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Correo).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Contrasena).IsRequired().HasMaxLength(100);
                entity.Property(e => e.EstadoCuenta).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Telefono).HasMaxLength(20);
                entity.HasOne(e => e.Rol)
                      .WithMany(t => t.Usuario)
                      .HasForeignKey(e => e.IdRol);
                entity.ToTable("Usuarios");
            });
            // Configuración de la entidad Roles
            modelBuilder.Entity<Roles>(entity =>
            {
                entity.HasKey(e => e.IDRol);
                entity.Property(e => e.NombreRol).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Descripcion).HasMaxLength(200);
                entity.ToTable("Roles");
            });
            // Configuración de la entidad Articulos
            modelBuilder.Entity<Articulos>(entity =>
            {
                entity.HasKey(e => e.IdArticulo);
                entity.Property(e => e.Titulo).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Categoria).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Contenido).IsRequired().HasMaxLength(50);
                entity.Property(e => e.FechaPublicacion).IsRequired();
                entity.Property(e => e.TotalVistas).IsRequired();
                entity.Property(e => e.CalificacionPromedio).HasColumnType("decimal(18, 0)").IsRequired();
                entity.Property(e => e.IdUsuario).IsRequired();
                // Relación con Usuarios
                entity.HasOne(e => e.Usuario)
                    .WithMany(u => u.Articulos)
                    .HasForeignKey(e => e.IdUsuario);
                entity.ToTable("Articulos");
            });

            // Configuración de la entidad Auditoria
            modelBuilder.Entity<Auditoria>(entity =>
            {
                entity.HasKey(e => e.IDLog);
                entity.Property(e => e.IDUsuario).IsRequired();
                entity.Property(e => e.TipoEvento).IsRequired().HasMaxLength(100);
                entity.Property(e => e.TablaAfectada).IsRequired();
                entity.Property(e => e.IDRegistro).IsRequired();
                entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(300);
                entity.Property(e => e.FechaEvento).IsRequired();
                entity.Property(e => e.DireccionIp).HasMaxLength(45);
                entity.HasOne(e => e.Usuario)
                      .WithMany(t => t.Auditorias)
                      .HasForeignKey(e => e.IDUsuario);
                entity.ToTable("Auditoria");
            });

            // Configuración de la entidad Domiciliarios
            modelBuilder.Entity<Domiciliarios>(entity =>
            {
                entity.HasKey(e => e.IdDomiciliario);
                entity.Property(e => e.NombreCompleto).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Telefono).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(50);
                entity.Property(e => e.EstadoActividad).IsRequired().HasMaxLength(20);
                entity.Property(e => e.IDUsuario).IsRequired();
             entity.HasOne(e => e.Usuario)
        .WithMany(t => t.Domiciliarios)
        .HasForeignKey(e => e.IDUsuario)
        .OnDelete(DeleteBehavior.Cascade); 

    entity.ToTable("Domiciliarios");
});
            //Configuracion de la entidada Reportes 
            modelBuilder.Entity<Reportes>(entity =>
            {
                entity.HasKey(e => e.IdReporte);
                entity.Property(e => e.TipoReporte).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(500);
                entity.Property(e => e.Titulo).IsRequired().HasMaxLength(200);
                entity.Property(e => e.FechaGeneracion).IsRequired();
                entity.Property(e => e.IdUsuario).IsRequired();
                entity.Property(e => e.IdOrigen).IsRequired();
                entity.Property(e => e.OrigenTabla).IsRequired().HasMaxLength(100);
                entity.HasOne(e => e.Usuario)
                      .WithMany(t => t.Reportes)
                      .HasForeignKey(e => e.IdUsuario);
                entity.ToTable("Reportes");
            });
            //Configuracion de la entidad Notificaciones
            modelBuilder.Entity<Notificaciones>(entity =>
             {
                 entity.HasKey(e => e.IdNotificacion);
                 entity.Property(e => e.IdUsuario).IsRequired();
                 entity.Property(e => e.Contenido).IsRequired().HasMaxLength(50);
                 entity.Property(e => e.FechaEnvio).IsRequired();
                 entity.Property(e => e.MedioEnvio).IsRequired().HasMaxLength(50);
                 entity.Property(e => e.IDTicket).IsRequired();
                 entity.HasOne(e => e.Usuario)
                       .WithMany(t => t.Notificaciones)
                       .HasForeignKey(e => e.IdUsuario);
                 entity.HasOne(e => e.Ticket)
                       .WithMany()
                       .HasForeignKey(e => e.IDTicket);
                 entity.ToTable("Notificaciones");
             });

            // Configuración de la entidad Pedidos
            modelBuilder.Entity<Pedidos>(entity =>
            {
                entity.HasKey(e => e.IdPedido);
                entity.Property(e => e.NumeroPedido).ValueGeneratedOnAdd();
                entity.HasIndex(e => e.NumeroPedido).IsUnique();
                entity.Property(e => e.FechaPedido).IsRequired();
                entity.Property(e => e.EstadoPedido).IsRequired().HasMaxLength(50);
                entity.Property(e => e.DireccionEntrega).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Observaciones).HasMaxLength(500);
                entity.Property(e => e.IdUsuario).IsRequired();
                entity.Property(e => e.IdDomiciliario).IsRequired();
                entity.HasOne(e => e.Usuario)
                      .WithMany(t => t.Pedidos)
                      .HasForeignKey(e => e.IdUsuario);
                entity.HasOne(e => e.Domiciliario)
                      .WithMany(t => t.Pedidos)
                      .HasForeignKey(e => e.IdDomiciliario);
                entity.ToTable("Pedidos");
            });

            // Configuración de la entidad Estadisticas
            modelBuilder.Entity<Estadisticas>(entity =>
            {
                entity.ToTable("Estadisticas");
                entity.HasKey(e => e.IdEstadistica);
                entity.Property(e => e.Periodo).HasMaxLength(50).IsRequired();
                entity.Property(e => e.FechaInicio).IsRequired();
                entity.Property(e => e.FechaFin).IsRequired();
                entity.Property(e => e.TipoGrafico).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Datos).HasColumnType("ntext").IsRequired();
                entity.Property(e => e.IdUsuario).IsRequired();
                entity.Property(e => e.ExportadoExcel).IsRequired();
                entity.Property(e => e.ExportadoPDF).IsRequired();
                entity.Property(e => e.FechaGeneracion).IsRequired();
                // RELACIÓN: Estadisticas -> Usuarios
                entity.HasOne(e => e.Usuario)
                      .WithMany(u => u.Estadisticas)
                      .HasForeignKey(e => e.IdUsuario);
            });

            // Configuración de la entidad ExportacionesEstadisticas
            modelBuilder.Entity<ExportacionesEstadisticas>(entity =>
            {
                entity.ToTable("ExportacionesEstadisticas");
                entity.HasKey(e => e.IdExportado);
                entity.Property(e => e.IdEstadistica).IsRequired();
                entity.Property(e => e.ExportadoPor).HasMaxLength(100).IsRequired();
                entity.Property(e => e.FechaExportacion).IsRequired();
                entity.Property(e => e.Formato).HasMaxLength(50).IsRequired();
                entity.HasOne(e => e.Estadistica)
                      .WithMany(e => e.ExportacionesEstadisticas)
                      .HasForeignKey(e => e.IdEstadistica)
                ;
            });

            // Configuración de la entidad Tecnicos
            modelBuilder.Entity<Tecnicos>(entity =>
            {
                entity.ToTable("Tecnicos");
                entity.HasKey(e => e.IdTecnico);
                entity.Property(e => e.IdUsuario).IsRequired();
                entity.Property(e => e.FechaRegistro).IsRequired();
                // RELACIÓN: Usuarios -> Tecnicos
                entity.HasOne(e => e.Usuario)
                      .WithMany(t => t.Tecnico)
                      .HasForeignKey(e => e.IdUsuario);
            });

            // Configuración de la entidad Tickets
            modelBuilder.Entity<Tickets>(entity =>
            {
                entity.ToTable("Tickets");
                entity.HasKey(e => e.IdTicket);
                entity.Property(e => e.NumeroTicket).ValueGeneratedOnAdd();
                entity.HasIndex(e => e.NumeroTicket).IsUnique();
                entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Categoria).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Prioridad).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Diagnostico).HasMaxLength(500);
                entity.Property(e => e.FallaEncontrada).HasMaxLength(300);
                entity.Property(e => e.PruebasRealizadas).HasMaxLength(300);
                entity.Property(e => e.Observaciones).HasMaxLength(500);
                entity.Property(e => e.Recomendaciones).HasMaxLength(500);
                entity.Property(e => e.FechaCreacion).IsRequired();
                entity.Property(e => e.IdEstado).IsRequired();
                entity.Property(e => e.IdUsuario).IsRequired();
                // RELACIÓN: Tickets -> Usuarios
                entity.HasOne(e => e.Usuario)
                      .WithMany(u => u.Tickets)
                      .HasForeignKey(e => e.IdUsuario);
                // RELACIÓN: Tickets -> EstadosTickets
                entity.HasOne(e => e.EstadoTicket)
                      .WithMany(et => et.Tickets)
                      .HasForeignKey(e => e.IdEstado);
                // RELACIÓN: Tickets -> Tecnicos
                entity.HasOne(e => e.Tecnico)
                      .WithMany(t => t.Tickets)
                      .HasForeignKey(e => e.IdTecnico)
                      .IsRequired(false);
                // RELACIÓN: Tickets -> Domiciliarios
                entity.HasOne(e => e.Domiciliario)
                      .WithMany(d => d.Tickets)
                      .HasForeignKey(e => e.IdDomiciliario)
                      .IsRequired(false);
            });

            // Configuracion de la entidad Estados tickets
            modelBuilder .Entity<EstadosTicket>(entity =>
            {
                entity.ToTable("EstadosTickets");
                entity.HasKey(e => e.IdEstado);
                entity.Property(e => e.NombreEstado).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Descripcion).HasMaxLength(200);
            });

            // Configuración de la entidad Evaluaciones
            modelBuilder.Entity<Evaluaciones>(entity =>
            {
                entity.ToTable("Evaluaciones");
                entity.HasKey(e => e.IdEvaluacion);
                entity.Property(e => e.IdTicket).IsRequired();
                entity.Property(e => e.IdUsuario).IsRequired();
                entity.Property(e => e.Calificacion).IsRequired();
                entity.Property(e => e.Comentario).HasMaxLength(500);
                entity.Property(e => e.FechaEvaluacion).IsRequired();
                // RELACIÓN: Evaluaciones -> Usuarios
                entity.HasOne(e => e.Usuario)
                      .WithMany(u => u.Evaluaciones)
                      .HasForeignKey(e => e.IdUsuario);
                // RELACIÓN: Evaluaciones -> Tickets
                entity.HasOne(e => e.Ticket)
                      .WithMany(t => t.Evaluaciones)
                      .HasForeignKey(e => e.IdTicket);
            });

            // Configuración de la entidad ProgresoTickets
            modelBuilder.Entity<ProgresoTickets>(entity =>
            {
                entity.ToTable("ProgresoTickets");
                entity.HasKey(e => e.IdProgreso);
                entity.Property(e => e.IdTicket).IsRequired();
                entity.Property(e => e.Porcentaje).IsRequired();
                entity.Property(e => e.Etapa).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Descripcion).HasMaxLength(500);
                entity.Property(e => e.FechaRegistro).IsRequired();
                // RELACIÓN: ProgresoTickets -> Tickets
                entity.HasOne(e => e.Ticket)
                      .WithMany(t => t.ProgresoTickets)
                      .HasForeignKey(e => e.IdTicket)
                      .OnDelete(DeleteBehavior.Cascade);
                // RELACIÓN: ProgresoTickets -> Tecnicos (opcional; nulo si lo registró un Administrador)
                entity.HasOne(e => e.Tecnico)
                      .WithMany()
                      .HasForeignKey(e => e.IdTecnico)
                      .IsRequired(false)
                      .OnDelete(DeleteBehavior.SetNull);
            });
            // Configuración de la entidad PasswordResetToken (restablecimiento de contraseña)
            modelBuilder.Entity<PasswordResetToken>(entity =>
            {
                entity.ToTable("PasswordResetTokens");
                entity.HasKey(e => e.IdToken);
                entity.Property(e => e.TokenHash).IsRequired().HasMaxLength(64);
                entity.Property(e => e.FechaExpiracion).IsRequired();
                entity.Property(e => e.FechaCreacion).IsRequired();
                entity.Property(e => e.SolicitadoDesdeIp).HasMaxLength(45);

                // Índice único: un token no puede repetirse y la búsqueda por hash debe ser rápida.
                entity.HasIndex(e => e.TokenHash).IsUnique();

                // Un usuario puede acumular tokens históricos; se borran en cascada con la cuenta.
                entity.HasOne(e => e.Usuario)
                      .WithMany()
                      .HasForeignKey(e => e.IdUsuario)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.Ignore(e => e.EstaVigente);
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}

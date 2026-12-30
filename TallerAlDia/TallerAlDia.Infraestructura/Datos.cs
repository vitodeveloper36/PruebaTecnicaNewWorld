using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace TallerAlDia.Infraestructura;

public class Usuario
{
    public required string Nombre { get; set; }
    public required string Rol { get; set; }
    public string Hash { get; set; } = "";
}

public class TallerDb(DbContextOptions<TallerDb> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Orden> Ordenes => Set<Orden>();
    public DbSet<Evento> Historial => Set<Evento>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        var usuarios = modelo.Entity<Usuario>();
        usuarios.HasKey(u => u.Nombre);
        usuarios.Property(u => u.Nombre).HasMaxLength(50);
        usuarios.Property(u => u.Rol).HasMaxLength(20);

        var ordenes = modelo.Entity<Orden>();
        ordenes.Property(o => o.Cliente).HasMaxLength(100);
        ordenes.Property(o => o.Vehiculo).HasMaxLength(100);
        ordenes.Property(o => o.Trabajo).HasMaxLength(500);
        ordenes.Property(o => o.Responsable).HasMaxLength(80);
        ordenes.Property(o => o.Estado).HasMaxLength(30);
        ordenes.Property(o => o.Codigo).HasMaxLength(20);
        ordenes.HasIndex(o => o.Codigo).IsUnique();
        ordenes.Property(o => o.Contacto).HasMaxLength(30);
        ordenes.HasMany(o => o.Reparaciones).WithOne().HasForeignKey(r => r.OrdenId);
        ordenes.Navigation(o => o.Reparaciones).HasField("reparaciones");
        modelo.Entity<Reparacion>().ToTable("Reparaciones");
        modelo.Entity<Reparacion>().Property(r => r.Descripcion).HasMaxLength(120);
        modelo.Entity<Reparacion>().Property(r => r.Estado).HasMaxLength(20);
        ordenes.Property(o => o.Version).IsRowVersion();
        ordenes.HasMany(o => o.Historial).WithOne().HasForeignKey(e => e.OrdenId);
        ordenes.Navigation(o => o.Historial).HasField("historial");

        modelo.Entity<Evento>().Property(e => e.Autor).HasMaxLength(50);
        modelo.Entity<Evento>().Property(e => e.Accion).HasMaxLength(200);
    }

    public async Task SembrarDemo()
    {
        if (await Usuarios.AnyAsync()) return;
        var hasher = new PasswordHasher<Usuario>();
        foreach (var rol in new[] { Roles.Encargado, Roles.Tecnico })
        {
            var usuario = new Usuario { Nombre = rol.ToLowerInvariant(), Rol = rol };
            usuario.Hash = hasher.HashPassword(usuario, "Taller!2026");
            Usuarios.Add(usuario);
        }
        var demo = new Orden {
            Vehiculo = "Kia Rio · ABCD12", Responsable = "tecnico",
            Trabajo = "Ruido al frenar y pérdida de potencia"
        };
        demo.Presupuestar("Cambiar pastillas de freno", 65000);
        demo.Presupuestar("Reemplazar bujías del motor", 45000);
        await new RepositorioOrdenes(this).Agregar(demo, "tecnico");
    }
}

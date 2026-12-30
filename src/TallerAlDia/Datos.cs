using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

public class Usuario
{
    [Key, MaxLength(50)] public required string Nombre { get; set; }
    [MaxLength(20)] public required string Rol { get; set; }
    public string Hash { get; set; } = "";
}

public class Orden
{
    public int Id { get; set; }
    [MaxLength(100)] public required string Cliente { get; set; }
    [MaxLength(100)] public required string Vehiculo { get; set; }
    [MaxLength(500)] public required string Trabajo { get; set; }
    [MaxLength(80)] public required string Responsable { get; set; }
    public DateOnly FechaPrometida { get; set; }
    [MaxLength(30)] public string Estado { get; set; } = "Recibida";
    [Timestamp] public byte[] Version { get; set; } = [];
    public bool Autorizada { get; set; }
    public List<Evento> Historial { get; } = [];
}

public class Evento
{
    public int Id { get; set; }
    public int OrdenId { get; set; }
    [MaxLength(50)] public required string Autor { get; set; }
    [MaxLength(200)] public string Accion { get; set; } = "Orden creada";
    public DateTimeOffset Fecha { get; set; } = DateTimeOffset.UtcNow;
}

public class TallerDb(DbContextOptions<TallerDb> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Orden> Ordenes => Set<Orden>();
    public DbSet<Evento> Historial => Set<Evento>();

    public async Task SembrarDemo()
    {
        if (await Usuarios.AnyAsync()) return;
        var hasher = new PasswordHasher<Usuario>();
        foreach (var rol in new[] { "Encargado", "Tecnico" })
        {
            var usuario = new Usuario { Nombre = rol.ToLowerInvariant(), Rol = rol };
            usuario.Hash = hasher.HashPassword(usuario, "Taller!2026");
            Usuarios.Add(usuario);
        }
        Ordenes.Add(new Orden {
            Cliente = "Camila Soto", Vehiculo = "Kia Rio · ABCD12",
            Trabajo = "Revisión de frenos", Responsable = "Daniel",
            FechaPrometida = DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            Historial = { new Evento { Autor = "encargado" } }
        });
        await SaveChangesAsync();
    }
}

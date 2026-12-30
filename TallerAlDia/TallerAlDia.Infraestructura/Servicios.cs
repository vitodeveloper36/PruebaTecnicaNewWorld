using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TallerAlDia.Aplicacion;

namespace TallerAlDia.Infraestructura;

internal sealed class AccesoSql(TallerDb db) : IAcceso
{
    public async Task<Cuenta?> Validar(string usuario, string clave)
    {
        var cuenta = await db.Usuarios.SingleOrDefaultAsync(u => u.Nombre == usuario.Trim());
        if (cuenta == null || new PasswordHasher<Usuario>().VerifyHashedPassword(
            cuenta, cuenta.Hash, clave) == PasswordVerificationResult.Failed)
            return null;
        return new Cuenta(cuenta.Nombre, cuenta.Rol);
    }
}

public static class Servicios
{
    public static void AgregarInfraestructura(this IServiceCollection servicios)
    {
        servicios.AddDbContext<TallerDb>((sp, opciones) =>
            opciones.UseSqlServer(sp.GetRequiredService<IConfiguration>().GetConnectionString("Taller")));
        servicios.AddScoped<IRepositorioOrdenes, RepositorioOrdenes>();
        servicios.AddScoped<IAcceso, AccesoSql>();
    }

    public static async Task PrepararBase(this IServiceProvider servicios, bool demo)
    {
        await using var scope = servicios.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TallerDb>();
        await db.Database.MigrateAsync();
        if (demo) await db.SembrarDemo();
    }
}

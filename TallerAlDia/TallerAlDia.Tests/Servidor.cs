using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace TallerAlDia.Tests;

public class Servidor : WebApplicationFactory<Program>
{
    readonly string cadena = new SqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("TALLER_SQL_TEST") ??
        "Server=localhost;Integrated Security=True;TrustServerCertificate=True")
    { InitialCatalog = $"TallerAlDia_Test_{Guid.NewGuid():N}" }.ConnectionString;

    public int Sentencias { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services => services.ConfigureDbContext<TallerDb>(options =>
            options.LogTo(_ => Sentencias++, [RelationalEventId.CommandExecuted])));
        builder.UseSetting("ConnectionStrings:Taller", cadena);
    }

    public TallerDb Datos() => new(new DbContextOptionsBuilder<TallerDb>().UseSqlServer(cadena).Options);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await using var db = Datos();
        await db.Database.EnsureDeletedAsync();
    }
}

public class Arranque
{
    [Fact]
    public async Task MigracionYDatosNoSeDuplican()
    {
        await using var servidor = new Servidor();
        using var cliente = servidor.CreateClient();
        (await cliente.GetAsync("/api/salud")).EnsureSuccessStatusCode();
        await using var db = servidor.Datos();
        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
        await db.Database.MigrateAsync();
        await db.SembrarDemo();
        Assert.Equal(2, await db.Usuarios.CountAsync());
        Assert.Single(await db.Ordenes.ToListAsync());
        Assert.Single(await db.Historial.ToListAsync());
    }
}

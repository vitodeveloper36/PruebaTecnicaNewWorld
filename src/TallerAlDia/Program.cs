using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<TallerDb>((services, options) =>
    options.UseSqlServer(services.GetRequiredService<IConfiguration>().GetConnectionString("Taller")));
var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TallerDb>();
    await db.Database.MigrateAsync();
    if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
        await db.SembrarDemo();
}

app.MapGet("/api/salud", () => Results.Ok(new { estado = "activo" }));
app.Run();

public partial class Program;

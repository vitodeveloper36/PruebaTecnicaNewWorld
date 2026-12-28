using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<TallerDb>((services, options) =>
    options.UseSqlServer(services.GetRequiredService<IConfiguration>().GetConnectionString("Taller")));
builder.Services.AddAuthentication("Cookies").AddCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromHours(4);
});
builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.SuppressMapClientErrors = true;
    options.InvalidModelStateResponseFactory = context =>
    {
        var campos = context.ModelState.Where(c => c.Value!.Errors.Count > 0)
            .ToDictionary(c => c.Key, c => c.Value!.Errors.Select(e =>
                string.IsNullOrEmpty(e.ErrorMessage) ? "Dato inválido." : e.ErrorMessage).ToArray());
        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(Errores.Crear(400, campos))
            { ContentTypes = { "application/problem+json" } };
    };
});
var app = builder.Build();
app.UseExceptionHandler(handler => handler.Run(ctx => Errores.Escribir(ctx, 500)));
app.UseStatusCodePages(c => Errores.Escribir(c.HttpContext, c.HttpContext.Response.StatusCode));
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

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


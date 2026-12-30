using TallerAlDia.Aplicacion;
using TallerAlDia.Infraestructura;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AgregarInfraestructura();
builder.Services.AddScoped<GestionOrdenes>();
builder.Services.AddAuthentication("Cookies").AddCookie(options =>
{
    options.LoginPath = "/";
    options.Events.OnRedirectToAccessDenied = contexto =>
        Errores.Escribir(contexto.HttpContext, StatusCodes.Status403Forbidden);
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromHours(4);
});
builder.Services.AddControllersWithViews().ConfigureApiBehaviorOptions(options =>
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
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await app.Services.PrepararBase(app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"));

app.MapGet("/api/salud", () => Results.Ok(new { estado = "activo" }));
app.Run();

public partial class Program;

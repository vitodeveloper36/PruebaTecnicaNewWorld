using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TallerAlDia.Tests;

public class Acceso : IClassFixture<Servidor>
{
    readonly HttpClient cliente;
    public Acceso(Servidor servidor) => cliente = servidor.CreateClient();

    [Theory]
    [InlineData("tecnico", "Tecnico")]
    [InlineData("encargado", "Encargado")]
    public async Task SesionConRolYSalida(string usuario, string rol)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/sesion", new { usuario, clave = "Taller!2026" });
        respuesta.EnsureSuccessStatusCode();
        var sesion = await cliente.GetFromJsonAsync<JsonElement>("/api/sesion");
        Assert.Equal(rol, sesion.GetProperty("rol").GetString());
        (await cliente.DeleteAsync("/api/sesion")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/sesion")).StatusCode);
    }

    [Theory]
    [InlineData("", 400)]
    [InlineData("incorrecta", 401)]
    public async Task ErrorUniforme(string clave, int status)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/sesion", new { usuario = "tecnico", clave });
        Assert.Equal(status, (int)respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        var error = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(status, error.GetProperty("status").GetInt32());
        Assert.True(error.TryGetProperty("errors", out var campos));
        if (status == 400) Assert.True(campos.TryGetProperty("Clave", out _));
    }
}

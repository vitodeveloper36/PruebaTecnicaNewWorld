using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TallerAlDia.Tests;

public class Cambios(Servidor servidor) : IClassFixture<Servidor>
{
    private record Lectura(byte[] Version);

    async Task<HttpClient> Sesion(string usuario)
    {
        var cliente = servidor.CreateClient();
        var login = await cliente.PostAsJsonAsync("/api/sesion", new { usuario, clave = "Taller!2026" });
        login.EnsureSuccessStatusCode();
        return cliente;
    }

    static async Task<string> Crear(HttpClient cliente)
    {
        var alta = await cliente.PostAsJsonAsync("/api/ordenes", new {
            cliente = "Lucía", vehiculo = "Kia Rio", trabajo = "Frenos",
            responsable = "Daniel", fechaPrometida = "2027-01-04"
        });
        alta.EnsureSuccessStatusCode();
        return alta.Headers.Location!.ToString();
    }

    static async Task<JsonElement> VerificarError(HttpResponseMessage respuesta, HttpStatusCode esperado)
    {
        Assert.Equal(esperado, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        var error = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)esperado, error.GetProperty("status").GetInt32());
        Assert.Equal(JsonValueKind.Object, error.GetProperty("errors").ValueKind);
        return error;
    }

    [Fact]
    public async Task SegundaEdicionDevuelve409YConservaElPrimerCambio()
    {
        using var tecnico = await Sesion("tecnico");
        using var encargado = await Sesion("encargado");
        var url = await Crear(tecnico);
        var lectura1 = await tecnico.GetFromJsonAsync<Lectura>(url);
        var lectura2 = await encargado.GetFromJsonAsync<Lectura>(url);
        Assert.Equal(lectura1!.Version, lectura2!.Version);

        var cambio = await tecnico.PutAsJsonAsync(url + "/estado", new { estado = "En reparación", lectura1.Version });
        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        var intento = await encargado.PutAsJsonAsync(url + "/estado", new { estado = "Lista", lectura2.Version });
        await VerificarError(intento, HttpStatusCode.Conflict);

        var actual = await encargado.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("En reparación", actual.GetProperty("estado").GetString());
        Assert.NotEqual(lectura1.Version, actual.GetProperty("version").GetBytesFromBase64());
        var eventos = actual.GetProperty("historial");
        Assert.Equal(2, eventos.GetArrayLength());
        Assert.Equal("tecnico", eventos[1].GetProperty("autor").GetString());
        Assert.Equal("Estado cambiado a En reparación", eventos[1].GetProperty("accion").GetString());
    }

    [Fact]
    public async Task SoloEncargadoAutorizaYRegistraMedioAutorYFecha()
    {
        using var tecnico = await Sesion("tecnico");
        using var encargado = await Sesion("encargado");
        var url = await Crear(tecnico);
        var orden = await tecnico.GetFromJsonAsync<Lectura>(url);
        var datos = new { medio = "Teléfono", orden!.Version };
        var ruta = url + "/autorizacion";

        await VerificarError(await tecnico.PutAsJsonAsync(ruta, datos), HttpStatusCode.Forbidden);
        var intacta = await tecnico.GetFromJsonAsync<JsonElement>(url);
        Assert.False(intacta.GetProperty("autorizada").GetBoolean());
        Assert.Equal(orden.Version, intacta.GetProperty("version").GetBytesFromBase64());
        Assert.Equal(1, intacta.GetProperty("historial").GetArrayLength());

        var invalida = await encargado.PutAsJsonAsync(ruta, new { medio = "Otro", orden.Version });
        var error = await VerificarError(invalida, HttpStatusCode.BadRequest);
        Assert.True(error.GetProperty("errors").TryGetProperty("Medio", out _));
        var inicio = DateTimeOffset.UtcNow;
        Assert.Equal(HttpStatusCode.NoContent, (await encargado.PutAsJsonAsync(ruta, datos)).StatusCode);
        await VerificarError(await encargado.PutAsJsonAsync(ruta, datos), HttpStatusCode.Conflict);
        var actual = await tecnico.GetFromJsonAsync<JsonElement>(url);
        Assert.True(actual.GetProperty("autorizada").GetBoolean());
        var eventos = actual.GetProperty("historial");
        Assert.Equal(2, eventos.GetArrayLength());
        Assert.Equal("encargado", eventos[1].GetProperty("autor").GetString());
        Assert.Equal("Presupuesto autorizado por Teléfono", eventos[1].GetProperty("accion").GetString());
        Assert.InRange(eventos[1].GetProperty("fecha").GetDateTimeOffset(), inicio, DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task RechazaEstadoYVersionInvalidos()
    {
        using var tecnico = await Sesion("tecnico");
        var url = await Crear(tecnico);
        var respuesta = await tecnico.PutAsJsonAsync(url + "/estado", new { estado = "Otra", version = "AQ==" });
        var error = await VerificarError(respuesta, HttpStatusCode.BadRequest);
        Assert.Equal(2, error.GetProperty("errors").EnumerateObject().Count());
    }
}

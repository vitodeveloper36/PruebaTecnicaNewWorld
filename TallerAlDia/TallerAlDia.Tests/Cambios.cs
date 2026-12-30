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
            reparaciones = new[] { new { descripcion = "Discos", precio = 35000 },
                new { descripcion = "Pastillas", precio = 18000 } }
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

    static object Aceptacion(byte[] version) => new {
        cliente = "Ana", contacto = "987654321", fechaPrometida = "2027-01-04",
        aceptado = true, medio = "Teléfono", version
    };

    [Fact]
    public async Task SegundaEdicionDevuelve409YConservaElPrimerCambio()
    {
        using var tecnico = await Sesion("tecnico");
        using var encargado = await Sesion("encargado");
        var url = await Crear(tecnico);
        var lectura1 = await tecnico.GetFromJsonAsync<Lectura>(url);
        var lectura2 = await encargado.GetFromJsonAsync<Lectura>(url);
        Assert.Equal(lectura1!.Version, lectura2!.Version);
        var ruta = url + "/autorizacion";
        (await encargado.PutAsJsonAsync(ruta, Aceptacion(lectura2.Version))).EnsureSuccessStatusCode();
        var actual = await encargado.GetFromJsonAsync<JsonElement>(url);
        var id = actual.GetProperty("reparaciones")[0].GetProperty("id").GetInt32();
        var intento = await tecnico.PostAsJsonAsync($"{url}/reparaciones/{id}/avanzar", lectura1);
        await VerificarError(intento, HttpStatusCode.Conflict);
        actual = await encargado.GetFromJsonAsync<JsonElement>(url);
        Assert.True(actual.GetProperty("autorizada").GetBoolean());
        Assert.NotEqual(lectura1.Version, actual.GetProperty("version").GetBytesFromBase64());
        Assert.Equal(2, actual.GetProperty("historial").GetArrayLength());
        Assert.Equal("Pendiente", actual.GetProperty("reparaciones")[0].GetProperty("estado").GetString());
    }

    [Fact]
    public async Task SoloEncargadoAutorizaYRegistraMedioAutorYFecha()
    {
        using var tecnico = await Sesion("tecnico");
        using var encargado = await Sesion("encargado");
        var url = await Crear(tecnico);
        var orden = await tecnico.GetFromJsonAsync<Lectura>(url);
        var datos = Aceptacion(orden!.Version);
        var ruta = url + "/autorizacion";
        await VerificarError(await tecnico.PutAsJsonAsync(ruta, datos), HttpStatusCode.Forbidden);
        var intacta = await tecnico.GetFromJsonAsync<JsonElement>(url);
        Assert.False(intacta.GetProperty("autorizada").GetBoolean());
        Assert.Equal(orden.Version, intacta.GetProperty("version").GetBytesFromBase64());
        Assert.Equal(1, intacta.GetProperty("historial").GetArrayLength());
        var invalida = await encargado.PutAsJsonAsync(ruta, new { medio = "Otro", orden.Version });
        var error = await VerificarError(invalida, HttpStatusCode.BadRequest);
        Assert.True(error.GetProperty("errors").TryGetProperty("Medio", out _));
        Assert.True(error.GetProperty("errors").TryGetProperty("Aceptado", out _));
        var inicio = DateTimeOffset.UtcNow;
        Assert.Equal(HttpStatusCode.NoContent, (await encargado.PutAsJsonAsync(ruta, datos)).StatusCode);
        var actual = await tecnico.GetFromJsonAsync<JsonElement>(url);
        Assert.True(actual.GetProperty("autorizada").GetBoolean());
        Assert.Equal(JsonValueKind.Null, actual.GetProperty("codigo").ValueKind);
        var eventos = actual.GetProperty("historial");
        Assert.Equal(2, eventos.GetArrayLength());
        Assert.Equal("encargado", eventos[1].GetProperty("autor").GetString());
        Assert.Equal("Presupuesto autorizado por Teléfono", eventos[1].GetProperty("accion").GetString());
        Assert.InRange(eventos[1].GetProperty("fecha").GetDateTimeOffset(), inicio, DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task ProgresoPorReparacionYEntregaSoloAlCompletarTodas()
    {
        using var tecnico = await Sesion("tecnico");
        using var encargado = await Sesion("encargado");
        var url = await Crear(tecnico);
        async Task<Lectura> Leer() => (await tecnico.GetFromJsonAsync<Lectura>(url))!;
        var inicial = await tecnico.GetFromJsonAsync<JsonElement>(url);
        var rutas = inicial.GetProperty("reparaciones").EnumerateArray()
            .Select(r => url + "/reparaciones/" + r.GetProperty("id") + "/avanzar").ToArray();
        await VerificarError(await tecnico.PostAsJsonAsync(rutas[0], await Leer()), HttpStatusCode.BadRequest);
        await VerificarError(await encargado.PostAsJsonAsync(rutas[0], await Leer()), HttpStatusCode.Forbidden);
        await VerificarError(await tecnico.PutAsJsonAsync(url + "/entrega", await Leer()), HttpStatusCode.Forbidden);
        (await encargado.PutAsJsonAsync(url + "/autorizacion", Aceptacion((await Leer()).Version))).EnsureSuccessStatusCode();
        await VerificarError(await encargado.PutAsJsonAsync(url + "/entrega", await Leer()), HttpStatusCode.BadRequest);

        for (int i = 0; i < rutas.Length; i++)
        {
            var antes = await Leer();
            (await tecnico.PostAsJsonAsync(rutas[i], antes)).EnsureSuccessStatusCode();
            await VerificarError(await tecnico.PostAsJsonAsync(rutas[i], antes), HttpStatusCode.Conflict);
            (await tecnico.PostAsJsonAsync(rutas[i], await Leer())).EnsureSuccessStatusCode();
            var orden = await encargado.GetFromJsonAsync<JsonElement>(url);
            Assert.Equal(i+1, orden.GetProperty("completadas").GetInt32());
            Assert.Equal(i == 0 ? "En reparación" : "Lista", orden.GetProperty("estado").GetString());
            Assert.Equal(53000, orden.GetProperty("total").GetInt64());
            Assert.Equal(20, orden.GetProperty("codigo").GetString()!.Length);
        }
        (await encargado.PutAsJsonAsync(url + "/entrega", await Leer())).EnsureSuccessStatusCode();
        var final = await tecnico.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("Entregada", final.GetProperty("estado").GetString());
    }

    [Fact]
    public async Task ElCatalogoExigeSuTarifaYPermiteTrabajosManuales()
    {
        using var tecnico = await Sesion("tecnico");
        object Presupuesto(int precio) => new {
            vehiculo = "Mazda", trabajo = "Mantención",
            reparaciones = new[] {
                new { descripcion = "Cambiar bujías", precio },
                new { descripcion = "Trabajo especial", precio = 12345 }
            }
        };
        var invalido = await tecnico.PostAsJsonAsync("/api/ordenes", Presupuesto(1));
        var error = await VerificarError(invalido, HttpStatusCode.BadRequest);
        Assert.True(error.GetProperty("errors").TryGetProperty("Reparaciones[0].Precio", out _));

        var tarifa = Aplicacion.Catalogo.PrecioDe("Cambiar bujías")!.Value;
        var alta = await tecnico.PostAsJsonAsync("/api/ordenes", Presupuesto(tarifa));
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var consulta = await tecnico.GetFromJsonAsync<JsonElement>(alta.Headers.Location);
        Assert.Equal(tarifa + 12345, consulta.GetProperty("total").GetInt64());
    }

    [Fact]
    public async Task RechazaPresupuestoInvalidoYAltaDelEncargado()
    {
        using var tecnico = await Sesion("tecnico");
        using var encargado = await Sesion("encargado");
        var datos = new { vehiculo = "Kia", trabajo = "Motor",
            reparaciones = new[] { new { descripcion = "Bujías", precio = -1 } } };
        await VerificarError(await encargado.PostAsJsonAsync("/api/ordenes", datos), HttpStatusCode.Forbidden);
        var error = await VerificarError(await tecnico.PostAsJsonAsync("/api/ordenes", datos), HttpStatusCode.BadRequest);
        Assert.True(error.GetProperty("errors").TryGetProperty("Reparaciones[0].Precio", out _));
    }
}

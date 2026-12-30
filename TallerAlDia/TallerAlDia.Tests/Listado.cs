using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit.Abstractions;

namespace TallerAlDia.Tests;

public class Listado(Servidor servidor, ITestOutputHelper salida) : IClassFixture<Servidor>
{
    async Task<HttpClient> Entrar()
    {
        var cliente = servidor.CreateClient();
        var respuesta = await cliente.PostAsJsonAsync("/api/sesion",
            new { usuario = "tecnico", clave = "Taller!2026" });
        respuesta.EnsureSuccessStatusCode();
        return cliente;
    }

    static Orden Nueva(string responsable, int dia, string estado = "Recibida", bool autorizada = false)
    {
        var orden = new Orden {
            Vehiculo = "Suzuki Swift", Trabajo = "Frenos", Responsable = responsable
        };
        orden.Presupuestar("Pastillas", 39000);
        if (autorizada || estado != "Recibida")
            orden.Autorizar("Ana Toro", "987654321", new DateOnly(2027, 1, dia), "Correo", "A" + Guid.NewGuid().ToString("N")[..19], "encargado");
        if (estado is "Lista" or "Entregada")
        {
            orden.Avanzar(0, "tecnico");
            orden.Avanzar(0, "tecnico");
            if (estado == "Entregada") orden.Entregar("encargado");
        }
        return orden;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task DosSentenciasIndependientesDelNumeroDeFilas(int cantidad)
    {
        using var cliente = await Entrar();
        await using var db = servidor.Datos();
        var nombre = $"Grupo{cantidad}";
        db.Ordenes.AddRange(Enumerable.Range(1, cantidad).Select(_ => Nueva(nombre, 2)));
        await db.SaveChangesAsync();

        var antes = servidor.Sentencias;
        var pagina = await cliente.GetFromJsonAsync<JsonElement>($"/api/ordenes?responsable={nombre}&tamano=50");
        var ejecutadas = servidor.Sentencias - antes;
        salida.WriteLine($"{cantidad} órdenes, {ejecutadas} sentencias SQL");
        Assert.Equal(cantidad, pagina.GetProperty("total").GetInt32());
        Assert.Equal(cantidad, pagina.GetProperty("ordenes").GetArrayLength());
        Assert.Equal(2, ejecutadas);
    }

    [Fact]
    public async Task FiltraOrdenaPorFechaDesempataPorIdYPagina()
    {
        using var cliente = await Entrar();
        await using var db = servidor.Datos();
        var tarde = Nueva("Inés", 5, autorizada: true);
        var a = Nueva("Inés", 1, autorizada: true);
        var b = Nueva("Inés", 1, autorizada: true);
        db.Ordenes.AddRange(tarde, a, b, Nueva("Inés", 2, "Lista"),
            Nueva("Inés", 3), Nueva("Inés", 1, "Entregada"), Nueva("José", 2));
        await db.SaveChangesAsync();

        const string url = "/api/ordenes?responsable=Inés&buscar=Swift";
        var pendientes = await cliente.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(5, pendientes.GetProperty("total").GetInt32());
        const string filtro = url + "&estado=Recibida&autorizada=true&tamano=2";
        var primera = await cliente.GetFromJsonAsync<JsonElement>(filtro);
        Assert.Equal(3, primera.GetProperty("total").GetInt32());
        var filas = primera.GetProperty("ordenes").EnumerateArray().Select(o => o.GetProperty("id").GetInt32());
        Assert.Equal(new[] { a.Id, b.Id }.Order(), filas);
        var segunda = await cliente.GetFromJsonAsync<JsonElement>(filtro + "&pagina=2");
        Assert.Equal(tarde.Id, Assert.Single(segunda.GetProperty("ordenes").EnumerateArray()).GetProperty("id").GetInt32());
        var inversa = await cliente.GetFromJsonAsync<JsonElement>(filtro + "&descendente=true");
        Assert.Equal(tarde.Id, inversa.GetProperty("ordenes")[0].GetProperty("id").GetInt32());
        var vacia = await cliente.GetFromJsonAsync<JsonElement>("/api/ordenes?buscar=Inexistente");
        Assert.Equal(0, vacia.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task ValidaFiltrosYExigeSesion()
    {
        using var anonimo = servidor.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/ordenes")).StatusCode);
        using var cliente = await Entrar();
        var respuesta = await cliente.GetAsync("/api/ordenes?pagina=0&tamano=51&estado=malo");
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var error = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3, error.GetProperty("errors").EnumerateObject().Count());
    }
}

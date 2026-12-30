using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace TallerAlDia.Tests;

public class Ordenes : IClassFixture<Servidor>
{
    readonly Servidor servidor;
    readonly HttpClient cliente;
    public Ordenes(Servidor servidor)
    {
        this.servidor = servidor;
        cliente = servidor.CreateClient();
    }

    static readonly object Datos = new {
        cliente = "Elena Paz", vehiculo = "Suzuki Swift", trabajo = "Cambio de aceite",
        reparaciones = new[] { new { descripcion = "Filtro", precio = 20000 } }, autorizada = true
    };

    async Task Entrar()
    {
        var login = await cliente.PostAsJsonAsync("/api/sesion",
            new { usuario = "tecnico", clave = "Taller!2026" });
        login.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task AltaYConsultaConAutorDeSesion()
    {
        await Entrar();
        var alta = await cliente.PostAsJsonAsync("/api/ordenes", Datos);
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var orden = await cliente.GetFromJsonAsync<JsonElement>(alta.Headers.Location);
        Assert.Equal("", orden.GetProperty("cliente").GetString());
        Assert.Equal(20000, orden.GetProperty("total").GetInt32());
        Assert.False(orden.GetProperty("autorizada").GetBoolean());
        var evento = Assert.Single(orden.GetProperty("historial").EnumerateArray());
        Assert.Equal("tecnico", evento.GetProperty("autor").GetString());
    }

    [Fact]
    public async Task FalloDelHistorialRevierteLaOrden()
    {
        await Entrar();
        await using var antes = servidor.Datos();
        var ordenes = await antes.Ordenes.CountAsync();
        var trabajos = await antes.Set<Reparacion>().CountAsync();
        var eventos = await antes.Historial.CountAsync();

        // Solo en la base temporal. SQL Server rechazará la segunda escritura.
        await antes.Database.ExecuteSqlRawAsync(
            "ALTER TABLE Historial WITH NOCHECK ADD CONSTRAINT FalloPrueba CHECK (1 = 0)");
        try
        {
            var alta = await cliente.PostAsJsonAsync("/api/ordenes", Datos);
            Assert.Equal(HttpStatusCode.InternalServerError, alta.StatusCode);
            var error = await alta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(500, error.GetProperty("status").GetInt32());
            await using var despues = servidor.Datos();
            Assert.Equal(ordenes, await despues.Ordenes.CountAsync());
            Assert.Equal(trabajos, await despues.Set<Reparacion>().CountAsync());
            Assert.Equal(eventos, await despues.Historial.CountAsync());
        }
        finally
        {
            await antes.Database.ExecuteSqlRawAsync("ALTER TABLE Historial DROP CONSTRAINT FalloPrueba");
        }
    }

    [Fact]
    public async Task RechazaAnonimosYDatosIncompletos()
    {
        var anonimo = await cliente.PostAsJsonAsync("/api/ordenes", Datos);
        Assert.Equal(HttpStatusCode.Unauthorized, anonimo.StatusCode);
        await Entrar();
        var alta = await cliente.PostAsJsonAsync("/api/ordenes", new { cliente = " " });
        Assert.Equal(HttpStatusCode.BadRequest, alta.StatusCode);
        var error = await alta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3, error.GetProperty("errors").EnumerateObject().Count());
    }
}

using System.Net;
using System.Text.RegularExpressions;

namespace TallerAlDia.Tests;

public class Mvc(Servidor servidor) : IClassFixture<Servidor>
{
    static string Campo(string html, string nombre)
    {
        var campo = Regex.Match(html, $"name=\"{nombre}\"[^>]*value=\"([^\"]+)\"");
        Assert.True(campo.Success, $"Falta el campo {nombre}");
        return WebUtility.HtmlDecode(campo.Groups[1].Value);
    }

    async Task<HttpClient> Ingresar(string usuario)
    {
        var cliente = servidor.CreateClient();
        var inicio = await cliente.GetStringAsync("/");
        var respuesta = await cliente.PostAsync("/entrar", new FormUrlEncodedContent(
            new Dictionary<string, string> {
                ["__RequestVerificationToken"] = Campo(inicio, "__RequestVerificationToken"),
                ["Usuario"] = usuario, ["Clave"] = "Taller!2026"
            }));
        respuesta.EnsureSuccessStatusCode();
        Assert.Contains("id=\"filas\"", await respuesta.Content.ReadAsStringAsync());
        return cliente;
    }

    [Fact]
    public async Task FormularioExigeTokenYConservaDatosInvalidos()
    {
        using var cliente = await Ingresar("encargado");
        var nueva = await cliente.GetStringAsync("/ordenes/nueva");
        var campos = new Dictionary<string, string> { ["Cliente"] = "Elena" };
        var rechazo = await cliente.PostAsync("/ordenes/nueva", new FormUrlEncodedContent(campos));
        Assert.Equal(HttpStatusCode.BadRequest, rechazo.StatusCode);
        campos["__RequestVerificationToken"] = Campo(nueva, "__RequestVerificationToken");
        var respuesta = await cliente.PostAsync("/ordenes/nueva", new FormUrlEncodedContent(campos));
        var html = await respuesta.Content.ReadAsStringAsync();
        Assert.Equal("Elena", Campo(html, "Cliente"));
        Assert.Contains("Describe el trabajo.", html);
    }

    [Fact]
    public async Task LasVistasMuestranPermisosYRecuperacionDelConflicto()
    {
        using var tecnico = await Ingresar("tecnico");
        using var encargado = await Ingresar("encargado");
        var ficha = await tecnico.GetStringAsync("/ordenes/1");
        Assert.DoesNotContain("Autorizar presupuesto", ficha);
        Assert.Contains("Autorizar presupuesto", await encargado.GetStringAsync("/ordenes/1"));
        var datos = new Dictionary<string, string> {
            ["__RequestVerificationToken"] = Campo(ficha, "__RequestVerificationToken"),
            ["version"] = Campo(ficha, "version"), ["estado"] = "Lista"
        };
        var prohibida = await tecnico.PostAsync("/ordenes/1/autorizacion", new FormUrlEncodedContent(datos));
        Assert.Equal(HttpStatusCode.Forbidden, prohibida.StatusCode);
        var guardado = await tecnico.PostAsync("/ordenes/1/estado", new FormUrlEncodedContent(datos));
        Assert.Contains("Estado cambiado a Lista", await guardado.Content.ReadAsStringAsync());
        datos["estado"] = "Entregada";
        var conflicto = await tecnico.PostAsync("/ordenes/1/estado", new FormUrlEncodedContent(datos));
        Assert.Equal(HttpStatusCode.Conflict, conflicto.StatusCode);
        Assert.Contains("Recargar orden", await conflicto.Content.ReadAsStringAsync());
    }
}

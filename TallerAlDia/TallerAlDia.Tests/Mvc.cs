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
        using var cliente = await Ingresar("tecnico");
        var nueva = await cliente.GetStringAsync("/ordenes/nueva");
        Assert.Contains("Cambiar buj", nueva);
        var campos = new Dictionary<string, string> { ["Vehiculo"] = "Mazda" };
        var rechazo = await cliente.PostAsync("/ordenes/nueva", new FormUrlEncodedContent(campos));
        Assert.Equal(HttpStatusCode.BadRequest, rechazo.StatusCode);
        campos["__RequestVerificationToken"] = Campo(nueva, "__RequestVerificationToken");
        var respuesta = await cliente.PostAsync("/ordenes/nueva", new FormUrlEncodedContent(campos));
        var html = await respuesta.Content.ReadAsStringAsync();
        Assert.Equal("Mazda", Campo(html, "Vehiculo"));
        Assert.Contains("Describe el problema informado.", html);
    }

    [Fact]
    public async Task LasVistasMuestranPermisosYRecuperacionDelConflicto()
    {
        using var tecnico = await Ingresar("tecnico");
        using var encargado = await Ingresar("encargado");
        var ficha = await tecnico.GetStringAsync("/ordenes/1");
        Assert.DoesNotContain("id=\"autorizar\"", ficha);
        Assert.DoesNotContain("id=\"nueva\"", await encargado.GetStringAsync("/ordenes"));
        Assert.Equal(HttpStatusCode.Forbidden, (await encargado.GetAsync("/ordenes/nueva")).StatusCode);
        var recepcion = await encargado.GetStringAsync("/ordenes/1");
        Assert.Contains("id=\"autorizar\"", recepcion);
        var datos = new Dictionary<string, string> {
            ["__RequestVerificationToken"] = Campo(recepcion, "__RequestVerificationToken"),
            ["version"] = Campo(recepcion, "version"), ["Cliente"] = "NombrePrivado",
            ["Contacto"] = "987654321", ["FechaPrometida"] = "2027-01-05",
            ["Medio"] = "Correo", ["Aceptado"] = "true"
        };
        var guardado = await encargado.PostAsync("/ordenes/1/autorizacion", new FormUrlEncodedContent(datos));
        var html = await guardado.Content.ReadAsStringAsync();
        Assert.Contains("Presupuesto autorizado por Correo", html);
        var conflicto = await encargado.PostAsync("/ordenes/1/autorizacion", new FormUrlEncodedContent(datos));
        Assert.Equal(HttpStatusCode.Conflict, conflicto.StatusCode);
        Assert.Contains("Recargar orden", await conflicto.Content.ReadAsStringAsync());

        using var cliente = servidor.CreateClient();
        var inicio = await cliente.GetStringAsync("/seguimiento");
        var consulta = new Dictionary<string,string> {
            ["__RequestVerificationToken"] = Campo(inicio, "__RequestVerificationToken"),
            ["codigo"] = "1"
        };
        async Task<string> Consultar() => await (await cliente.PostAsync("/seguimiento",
            new FormUrlEncodedContent(consulta))).Content.ReadAsStringAsync();
        Assert.DoesNotContain("Cambiar pastillas", await Consultar());
        consulta["codigo"] = Regex.Match(html, "id=\"codigo\">([A-F0-9]{20})").Groups[1].Value;
        var avance = await Consultar();
        Assert.Contains("Cambiar pastillas", avance);
        Assert.DoesNotContain("NombrePrivado", avance);
        Assert.DoesNotContain("987654321", avance);
        Assert.DoesNotContain("ABCD12", avance);
    }
}

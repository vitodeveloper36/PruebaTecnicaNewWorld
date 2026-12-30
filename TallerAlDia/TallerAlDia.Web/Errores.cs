using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace TallerAlDia.Web;

public static class Errores
{
    public static ValidationProblemDetails Crear(int status, IDictionary<string,string[]>? campos = null)
        => new(campos ?? new Dictionary<string,string[]>())
        {
            Status = status,
            Title = status switch
            {
                400 => "Revisa los datos enviados.",
                401 => "Inicia sesión o revisa tus credenciales.",
                403 => "Tu rol no permite esta acción.",
                404 => "Recurso no encontrado.",
                409 => "La orden cambió. Recarga sus datos.",
                500 => "No se pudo completar la operación.",
                _ => ReasonPhrases.GetReasonPhrase(status)
            }
        };

    public static Task Escribir(HttpContext ctx, int status)
    {
        ctx.Response.StatusCode = status;
        return ctx.Response.WriteAsJsonAsync(Crear(status), options: null,
            contentType: "application/problem+json");
    }
}

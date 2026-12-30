using Microsoft.AspNetCore.Mvc;
using TallerAlDia.Aplicacion;

namespace TallerAlDia.Web.Controllers;

[AutoValidateAntiforgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class SeguimientoController(GestionOrdenes gestion) : Controller
{
    [HttpGet("/seguimiento")]
    public IActionResult Index() => View();

    [HttpPost("/seguimiento")]
    public async Task<IActionResult> Consultar([FromForm] string? codigo)
    {
        var clave = (codigo ?? "").Replace("-", "").Replace(" ", "").ToUpperInvariant();
        var avance = clave.Length == 20 && clave.All(char.IsAsciiHexDigit)
            ? await gestion.Seguir(clave) : null;
        if (avance == null) ModelState.AddModelError("", "No encontramos ese código. Revísalo con el taller.");
        else ViewData["Codigo"] = clave;
        return View("Index", avance);
    }
}

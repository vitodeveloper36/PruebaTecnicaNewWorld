using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TallerAlDia.Aplicacion;

namespace TallerAlDia.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken, Route("ordenes")]
public sealed class OrdenesController(GestionOrdenes gestion) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] FiltroOrdenes filtro)
    {
        if (!ModelState.IsValid) return RedirectToAction(nameof(Index));
        return View(new ListaOrdenes(filtro, await gestion.Listar(filtro)));
    }

    [HttpGet("nueva")]
    public IActionResult Nueva() => View();

    [HttpPost("nueva")]
    public async Task<IActionResult> Crear(NuevaOrden datos)
    {
        if (!ModelState.IsValid) return View("Nueva", datos);
        var orden = await gestion.Crear(datos, User.Identity!.Name!);
        return RedirectToAction(nameof(Detalle), new { orden.Id });
    }

    [HttpGet("{id:int}")]
    public Task<IActionResult> Detalle(int id) => Mostrar(id);

    [HttpPost("{id:int}/estado")]
    public async Task<IActionResult> Estado(int id, CambioEstado datos)
    {
        if (!ModelState.IsValid) return await Mostrar(id);
        return await Responder(id, await gestion.CambiarEstado(id, datos, User.Identity!.Name!));
    }

    [Authorize(Roles = Roles.Encargado), HttpPost("{id:int}/autorizacion")]
    public async Task<IActionResult> Autorizar(int id, Autorizacion datos)
    {
        if (!ModelState.IsValid) return await Mostrar(id);
        var cuenta = new Cuenta(User.Identity!.Name!, User.FindFirstValue(ClaimTypes.Role)!);
        return await Responder(id, await gestion.Autorizar(id, datos, cuenta));
    }

    private async Task<IActionResult> Mostrar(int id, bool conflicto = false)
    {
        var orden = await gestion.Consultar(id);
        if (orden == null) return NotFound();
        if (conflicto) Response.StatusCode = StatusCodes.Status409Conflict;
        return View("Detalle", new DetalleOrden(orden, conflicto));
    }

    private async Task<IActionResult> Responder(int id, ResultadoCambio resultado) => resultado switch
    {
        ResultadoCambio.Guardado => RedirectToAction(nameof(Detalle), new { id }),
        ResultadoCambio.Conflicto => await Mostrar(id, true),
        ResultadoCambio.Prohibido => Forbid(),
        ResultadoCambio.NoExiste => NotFound(),
        _ => throw new ArgumentOutOfRangeException(nameof(resultado))
    };
}

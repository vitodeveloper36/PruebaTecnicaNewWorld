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

    private Cuenta Actual => new(User.Identity!.Name!, User.FindFirstValue(ClaimTypes.Role)!);

    [Authorize(Roles = Roles.Tecnico), HttpGet("nueva")]
    public IActionResult Nueva() => View(new NuevaOrden { Reparaciones = [new()] });

    [Authorize(Roles = Roles.Tecnico), HttpPost("nueva")]
    public async Task<IActionResult> Crear(NuevaOrden datos)
    {
        if (!ModelState.IsValid)
        {
            if (datos.Reparaciones.Count == 0) datos.Reparaciones.Add(new());
            return View("Nueva", datos);
        }
        var orden = await gestion.Crear(datos, Actual);
        if (orden == null) return Forbid();
        return RedirectToAction(nameof(Detalle), new { orden.Id });
    }

    [HttpGet("{id:int}")]
    public Task<IActionResult> Detalle(int id) => Mostrar(id);

    [Authorize(Roles = Roles.Tecnico), HttpPost("{id:int}/reparaciones/{tarea:int}/avanzar")]
    public async Task<IActionResult> Avanzar(int id, int tarea, ConVersion datos)
    {
        if (!ModelState.IsValid) return await Mostrar(id);
        return await Responder(id, await gestion.Avanzar(id, tarea, datos, Actual));
    }

    [Authorize(Roles = Roles.Encargado), HttpPost("{id:int}/autorizacion")]
    public async Task<IActionResult> Autorizar(int id, Autorizacion datos)
    {
        if (!ModelState.IsValid) return await Mostrar(id);
        return await Responder(id, await gestion.Autorizar(id, datos, Actual));
    }

    [Authorize(Roles = Roles.Encargado), HttpPost("{id:int}/entrega")]
    public async Task<IActionResult> Entregar(int id, ConVersion datos)
    {
        if (!ModelState.IsValid) return await Mostrar(id);
        return await Responder(id, await gestion.Entregar(id, datos, Actual));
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
        ResultadoCambio.NoPermitido => await Mostrar(id, true),
        ResultadoCambio.NoExiste => NotFound(),
        _ => throw new ArgumentOutOfRangeException(nameof(resultado))
    };
}

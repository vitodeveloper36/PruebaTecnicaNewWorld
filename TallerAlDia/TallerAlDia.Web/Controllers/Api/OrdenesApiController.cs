using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TallerAlDia.Aplicacion;

namespace TallerAlDia.Web.Controllers.Api;

[Authorize, ApiController, Route("api/ordenes")]
public class OrdenesApiController(GestionOrdenes gestion) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] FiltroOrdenes filtro)
        => Ok(await gestion.Listar(filtro));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Consultar(int id)
    {
        var orden = await gestion.Consultar(id);
        return orden == null ? NotFound() : Ok(orden);
    }

    [HttpPost]
    public async Task<IActionResult> Crear(NuevaOrden datos)
    {
        var orden = await gestion.Crear(datos, User.Identity!.Name!);
        return CreatedAtAction(nameof(Consultar), new { orden.Id }, orden);
    }

    [Authorize(Roles = Roles.Encargado), HttpPut("{id:int}/autorizacion")]
    public async Task<IActionResult> Autorizar(int id, Autorizacion datos)
    {
        var cuenta = new Cuenta(User.Identity!.Name!, User.FindFirstValue(ClaimTypes.Role)!);
        return Responder(await gestion.Autorizar(id, datos, cuenta));
    }

    [HttpPut("{id:int}/estado")]
    public async Task<IActionResult> CambiarEstado(int id, CambioEstado datos)
        => Responder(await gestion.CambiarEstado(id, datos, User.Identity!.Name!));

    private IActionResult Responder(ResultadoCambio resultado) => resultado switch
    {
        ResultadoCambio.NoExiste => NotFound(),
        ResultadoCambio.Conflicto => Conflict(),
        ResultadoCambio.Prohibido => Forbid(),
        ResultadoCambio.Guardado => NoContent(),
        _ => throw new ArgumentOutOfRangeException(nameof(resultado))
    };
}

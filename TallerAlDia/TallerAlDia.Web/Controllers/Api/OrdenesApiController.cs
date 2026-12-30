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
        if (orden == null) return NotFound();
        var encargado = User.IsInRole(Roles.Encargado);
        return Ok(new {
            orden.Id, orden.Vehiculo, orden.Trabajo, orden.Responsable, orden.Cliente,
            orden.Estado, orden.Autorizada, orden.FechaPrometida, orden.Version, orden.Historial,
            orden.Reparaciones, orden.Total, orden.Completadas,
            Codigo = encargado ? orden.Codigo : null, Contacto = encargado ? orden.Contacto : null
        });
    }

    private Cuenta Actual => new(User.Identity!.Name!, User.FindFirstValue(ClaimTypes.Role)!);

    [Authorize(Roles = Roles.Tecnico), HttpPost]
    public async Task<IActionResult> Crear(NuevaOrden datos)
    {
        var orden = await gestion.Crear(datos, Actual);
        if (orden == null) return Forbid();
        return CreatedAtAction(nameof(Consultar), new { orden.Id }, orden);
    }

    [Authorize(Roles = Roles.Encargado), HttpPut("{id:int}/autorizacion")]
    public async Task<IActionResult> Autorizar(int id, Autorizacion datos)
        => Responder(await gestion.Autorizar(id, datos, Actual));

    [Authorize(Roles = Roles.Tecnico), HttpPost("{id:int}/reparaciones/{tarea:int}/avanzar")]
    public async Task<IActionResult> Avanzar(int id, int tarea, ConVersion datos)
        => Responder(await gestion.Avanzar(id, tarea, datos, Actual));

    [Authorize(Roles = Roles.Encargado), HttpPut("{id:int}/entrega")]
    public async Task<IActionResult> Entregar(int id, ConVersion datos)
        => Responder(await gestion.Entregar(id, datos, Actual));

    private IActionResult Responder(ResultadoCambio resultado) => resultado switch
    {
        ResultadoCambio.NoExiste => NotFound(),
        ResultadoCambio.Conflicto => Conflict(),
        ResultadoCambio.Prohibido => Forbid(),
        ResultadoCambio.NoPermitido => BadRequest(Errores.Crear(400,
            new Dictionary<string, string[]> { ["Estado"] = ["La orden no permite esa acción."] })),
        ResultadoCambio.Guardado => NoContent(),
        _ => throw new ArgumentOutOfRangeException(nameof(resultado))
    };
}

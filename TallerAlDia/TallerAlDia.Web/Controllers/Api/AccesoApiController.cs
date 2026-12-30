using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using TallerAlDia.Aplicacion;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace TallerAlDia.Web.Controllers.Api;

[ApiController, Route("api/sesion")]
public class AccesoApiController(IAcceso acceso) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Entrar(Credenciales datos)
    {
        var cuenta = await acceso.Validar(datos.Usuario, datos.Clave);
        if (cuenta == null) return Unauthorized();

        await HttpContext.IniciarSesion(cuenta);
        return Ok(new { cuenta.Nombre, cuenta.Rol });
    }

    [Authorize, HttpGet]
    public IActionResult Ver() => Ok(new {
        nombre = User.Identity!.Name, rol = User.FindFirstValue(ClaimTypes.Role)
    });

    [Authorize, HttpDelete]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }
}

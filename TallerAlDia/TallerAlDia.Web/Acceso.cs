using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using TallerAlDia.Aplicacion;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace TallerAlDia.Web;

public record Credenciales(
    [Required(ErrorMessage = "Ingresa tu usuario."), MaxLength(50)] string Usuario,
    [Required(ErrorMessage = "Ingresa tu clave."), MaxLength(128)] string Clave);

[ApiController, Route("api/sesion")]
public class AccesoController(IAcceso acceso) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Entrar(Credenciales datos)
    {
        var cuenta = await acceso.Validar(datos.Usuario, datos.Clave);
        if (cuenta == null) return Unauthorized();

        var identidad = new ClaimsIdentity([
            new Claim(ClaimTypes.Name, cuenta.Nombre),
            new Claim(ClaimTypes.Role, cuenta.Rol)
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identidad));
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

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TallerAlDia.Aplicacion;

namespace TallerAlDia.Web.Controllers;

internal static class Sesion
{
    public static Task IniciarSesion(this HttpContext contexto, Cuenta cuenta)
    {
        var identidad = new ClaimsIdentity([
            new Claim(ClaimTypes.Name, cuenta.Nombre),
            new Claim(ClaimTypes.Role, cuenta.Rol)
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        return contexto.SignInAsync(new ClaimsPrincipal(identidad));
    }
}

[AutoValidateAntiforgeryToken]
public sealed class AccesoController(IAcceso acceso) : Controller
{
    [HttpGet("/")]
    public IActionResult Inicio() => User.Identity!.IsAuthenticated
        ? RedirectToAction("Index", "Ordenes") : View();

    [HttpPost("/entrar")]
    public async Task<IActionResult> Entrar(Credenciales datos)
    {
        if (!ModelState.IsValid) return View("Inicio", datos);
        var cuenta = await acceso.Validar(datos.Usuario, datos.Clave);
        if (cuenta == null)
        {
            ModelState.AddModelError("", "Revisa tu usuario y contraseña.");
            return View("Inicio", datos);
        }
        await HttpContext.IniciarSesion(cuenta);
        return RedirectToAction("Index", "Ordenes");
    }

    [Authorize, HttpPost("/salir")]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Inicio));
    }
}

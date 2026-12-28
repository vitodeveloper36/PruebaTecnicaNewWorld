using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

public record Credenciales(
    [Required(ErrorMessage = "Ingresa tu usuario."), MaxLength(50)] string Usuario,
    [Required(ErrorMessage = "Ingresa tu clave."), MaxLength(128)] string Clave);

[ApiController, Route("api/sesion")]
public class AccesoController(TallerDb db) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Entrar(Credenciales datos)
    {
        var cuenta = await db.Usuarios.SingleOrDefaultAsync(u => u.Nombre == datos.Usuario.Trim());
        if (cuenta == null || new PasswordHasher<Usuario>().VerifyHashedPassword(
            cuenta, cuenta.Hash, datos.Clave) == PasswordVerificationResult.Failed)
            return Unauthorized();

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

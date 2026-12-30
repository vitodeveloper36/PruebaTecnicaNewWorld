using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

public record NuevaOrden(
    [Required(ErrorMessage = "Indica el cliente."), MaxLength(100)] string Cliente,
    [Required(ErrorMessage = "Indica el vehículo."), MaxLength(100)] string Vehiculo,
    [Required(ErrorMessage = "Describe el trabajo."), MaxLength(500)] string Trabajo,
    [Required(ErrorMessage = "Indica el responsable."), MaxLength(80)] string Responsable,
    [Required(ErrorMessage = "Indica la fecha prometida.")] DateOnly? FechaPrometida);

public record Autorizacion(
    [Required, AllowedValues("Teléfono", "WhatsApp", "Correo", "Presencial",
        ErrorMessage = "Indica cómo autorizó el cliente.")] string Medio,
    [Required, Length(8, 8, ErrorMessage = "Recarga la orden para obtener su versión.")] byte[] Version);

public record CambioEstado(
    [Required, AllowedValues("Recibida", "En reparación", "Lista", "Entregada",
        ErrorMessage = "Selecciona un estado válido.")] string Estado,
    [Required, Length(8, 8, ErrorMessage = "Recarga la orden para obtener su versión.")] byte[] Version);

[Authorize, ApiController, Route("api/ordenes")]
public class OrdenesController(TallerDb db) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Consultar(int id)
    {
        var orden = await db.Ordenes.AsNoTracking()
            .Include(o => o.Historial.OrderBy(e => e.Id))
            .SingleOrDefaultAsync(o => o.Id == id);
        return orden == null ? NotFound() : Ok(orden);
    }

    [Authorize(Roles = "Encargado"), HttpPut("{id:int}/autorizacion")]
    public async Task<IActionResult> Autorizar(int id, Autorizacion datos)
    {
        var orden = await db.Ordenes.FindAsync(id);
        if (orden == null) return NotFound();
        if (!orden.Version.SequenceEqual(datos.Version)) return Conflict();
        if (orden.Autorizada) return NoContent();

        orden.Autorizada = true;
        return await GuardarCambio(orden, $"Presupuesto autorizado por {datos.Medio}");
    }

    [HttpPut("{id:int}/estado")]
    public async Task<IActionResult> CambiarEstado(int id, CambioEstado datos)
    {
        var orden = await db.Ordenes.FindAsync(id);
        if (orden == null) return NotFound();
        if (!orden.Version.SequenceEqual(datos.Version)) return Conflict();
        if (orden.Estado == datos.Estado) return NoContent();

        orden.Estado = datos.Estado;
        return await GuardarCambio(orden, $"Estado cambiado a {orden.Estado}");
    }

    private async Task<IActionResult> GuardarCambio(Orden orden, string accion)
    {
        orden.Historial.Add(new Evento { Autor = User.Identity!.Name!, Accion = accion });
        try
        {
            // EF comprueba la versión en el UPDATE y guarda el evento en la misma transacción.
            await db.SaveChangesAsync();
            return NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict();
        }
    }

    [HttpPost]
    public async Task<IActionResult> Crear(NuevaOrden datos)
    {
        var orden = new Orden
        {
            Cliente = datos.Cliente.Trim(),
            Vehiculo = datos.Vehiculo.Trim(),
            Trabajo = datos.Trabajo.Trim(),
            Responsable = datos.Responsable.Trim(),
            FechaPrometida = datos.FechaPrometida!.Value
        };

        // La primera escritura asigna el Id. Solo confirmamos tras guardar también el historial.
        await using var transaccion = await db.Database.BeginTransactionAsync();
        db.Ordenes.Add(orden);
        await db.SaveChangesAsync();
        db.Historial.Add(new Evento { OrdenId = orden.Id, Autor = User.Identity!.Name! });
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        return CreatedAtAction(nameof(Consultar), new { orden.Id }, orden);
    }
}

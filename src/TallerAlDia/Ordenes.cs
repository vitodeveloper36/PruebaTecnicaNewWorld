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

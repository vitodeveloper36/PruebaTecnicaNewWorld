using Microsoft.EntityFrameworkCore;
using TallerAlDia.Aplicacion;

namespace TallerAlDia.Infraestructura;

internal sealed class RepositorioOrdenes(TallerDb db) : IRepositorioOrdenes
{
    public async Task<PaginaOrdenes> Listar(FiltroOrdenes filtro)
    {
        var consulta = db.Ordenes.AsNoTracking();
        consulta = filtro.Estado switch
        {
            "Pendientes" => consulta.Where(o => o.Estado != Orden.Entregada),
            "Todas" => consulta,
            _ => consulta.Where(o => o.Estado == filtro.Estado)
        };
        if (!string.IsNullOrWhiteSpace(filtro.Responsable))
            consulta = consulta.Where(o => o.Responsable.Contains(filtro.Responsable.Trim()));
        if (filtro.Autorizada.HasValue)
            consulta = consulta.Where(o => o.Autorizada == filtro.Autorizada.Value);
        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            consulta = consulta.Where(o => o.Cliente.Contains(texto) || o.Vehiculo.Contains(texto));
        }

        var total = await consulta.CountAsync();
        var ordenadas = filtro.Descendente
            ? consulta.OrderByDescending(o => o.FechaPrometida)
            : consulta.OrderBy(o => o.FechaPrometida);
        var ordenes = await ordenadas.ThenBy(o => o.Id)
            .Skip((filtro.Pagina - 1) * filtro.Tamano).Take(filtro.Tamano)
            .Select(o => new ResumenOrden(o.Id, o.Cliente, o.Vehiculo, o.Trabajo, o.Responsable,
                o.FechaPrometida, o.Estado, o.Autorizada, o.Reparaciones.Sum(r => (long)r.Precio),
                o.Reparaciones.Count, o.Reparaciones.Count(r => r.Estado == Reparacion.Terminada))).ToListAsync();
        return new PaginaOrdenes(total, filtro.Pagina, filtro.Tamano, ordenes);
    }

    public Task<Orden?> Consultar(int id) => db.Ordenes.AsNoTracking()
        .AsSplitQuery().Include(o => o.Reparaciones.OrderBy(r => r.Id))
        .Include(o => o.Historial.OrderBy(e => e.Id))
        .SingleOrDefaultAsync(o => o.Id == id);

    public Task<Orden?> ParaEditar(int id) => db.Ordenes
        .Include(o => o.Reparaciones).SingleOrDefaultAsync(o => o.Id == id);

    public Task<Seguimiento?> Seguir(string codigo) => db.Ordenes.AsNoTracking()
        .Where(o => o.Autorizada && o.Codigo == codigo)
        .Select(o => new Seguimiento(o.Estado, o.FechaPrometida,
            o.Reparaciones.OrderBy(r => r.Id)
                .Select(r => new Paso(r.Descripcion, r.Precio, r.Estado)).ToList()))
        .SingleOrDefaultAsync();

    public async Task Agregar(Orden orden, string autor)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync();
        db.Ordenes.Add(orden);
        await db.SaveChangesAsync();
        orden.RegistrarAlta(autor);
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
    }

    public async Task<bool> Guardar(Orden orden)
    {
        try
        {
            // EF comprueba la versión en el UPDATE y guarda el evento en la misma transacción.
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}

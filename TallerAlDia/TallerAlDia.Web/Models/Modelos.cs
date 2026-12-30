using System.ComponentModel.DataAnnotations;
using TallerAlDia.Aplicacion;

namespace TallerAlDia.Web.Models;

public record Credenciales(
    [Required(ErrorMessage = "Ingresa tu usuario."), MaxLength(50)] string Usuario,
    [Required(ErrorMessage = "Ingresa tu clave."), MaxLength(128)] string Clave);


public record ListaOrdenes(FiltroOrdenes Filtro, PaginaOrdenes Resultado)
{
    public int Paginas => (int)Math.Ceiling((double)Resultado.Total / Resultado.Tamano);
}

public record DetalleOrden(Orden Orden, bool Conflicto = false);

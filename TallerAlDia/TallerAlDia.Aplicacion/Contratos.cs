using System.ComponentModel.DataAnnotations;

namespace TallerAlDia.Aplicacion;

public record Cuenta(string Nombre, string Rol);

public interface IAcceso
{
    Task<Cuenta?> Validar(string usuario, string clave);
}

public record ResumenOrden(int Id, string Cliente, string Vehiculo, string Trabajo, string Responsable,
    DateOnly FechaPrometida, string Estado, bool Autorizada);
public record PaginaOrdenes(int Total, int Pagina, int Tamano, IReadOnlyList<ResumenOrden> Ordenes);

public interface IRepositorioOrdenes
{
    Task<PaginaOrdenes> Listar(FiltroOrdenes filtro);
    Task<Orden?> Consultar(int id);
    Task<Orden?> ParaEditar(int id);
    Task Agregar(Orden orden, string autor);
    Task<bool> Guardar(Orden orden);
}

public record NuevaOrden(
    [Required(ErrorMessage = "Indica el cliente."), MaxLength(100)] string Cliente,
    [Required(ErrorMessage = "Indica el vehículo."), MaxLength(100)] string Vehiculo,
    [Required(ErrorMessage = "Describe el trabajo."), MaxLength(500)] string Trabajo,
    [Required(ErrorMessage = "Indica el responsable."), MaxLength(80)] string Responsable,
    [Required(ErrorMessage = "Indica la fecha prometida.")] DateOnly? FechaPrometida);

public record Autorizacion(
    [Required(ErrorMessage = "Indica el medio de autorización."), AllowedValues(Orden.Telefono, Orden.WhatsApp, Orden.Correo, Orden.Presencial,
        ErrorMessage = "Indica cómo autorizó el cliente.")] string Medio,
    [Required(ErrorMessage = "Recarga la orden para obtener su versión."), Length(8, 8, ErrorMessage = "Recarga la orden para obtener su versión.")] byte[] Version);

public record CambioEstado(
    [Required(ErrorMessage = "Selecciona un estado."), AllowedValues(Orden.Recibida, Orden.EnReparacion, Orden.Lista, Orden.Entregada,
        ErrorMessage = "Selecciona un estado válido.")] string Estado,
    [Required(ErrorMessage = "Recarga la orden para obtener su versión."), Length(8, 8, ErrorMessage = "Recarga la orden para obtener su versión.")] byte[] Version);

public class FiltroOrdenes
{
    [MaxLength(100)] public string? Buscar { get; set; }
    [MaxLength(80)] public string? Responsable { get; set; }
    [Required, AllowedValues("Pendientes", "Todas", Orden.Recibida, Orden.EnReparacion, Orden.Lista, Orden.Entregada,
        ErrorMessage = "Selecciona un estado válido.")]
    public string Estado { get; set; } = "Pendientes";
    public bool? Autorizada { get; set; }
    public bool Descendente { get; set; }
    [Range(1, 1000000, ErrorMessage = "Página fuera de rango.")] public int Pagina { get; set; } = 1;
    [Range(1, 50, ErrorMessage = "Solicita entre 1 y 50 órdenes.")] public int Tamano { get; set; } = 10;
}

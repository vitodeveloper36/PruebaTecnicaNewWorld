using System.ComponentModel.DataAnnotations;

namespace TallerAlDia.Aplicacion;

public record Cuenta(string Nombre, string Rol);

public interface IAcceso
{
    Task<Cuenta?> Validar(string usuario, string clave);
}

public record ResumenOrden(int Id, string Cliente, string Vehiculo, string Trabajo, string Responsable,
    DateOnly? FechaPrometida, string Estado, bool Autorizada, long Total, int Cantidad, int Completadas);
public record Paso(string Descripcion, int Precio, string Estado);
public record Seguimiento(string Estado, DateOnly? FechaPrometida, IReadOnlyList<Paso> Pasos)
{
    public int Completadas => Pasos.Count(p => p.Estado == Reparacion.Terminada);
    public long Total => Pasos.Sum(p => (long)p.Precio);
}
public record PaginaOrdenes(int Total, int Pagina, int Tamano, IReadOnlyList<ResumenOrden> Ordenes);

public interface IRepositorioOrdenes
{
    Task<PaginaOrdenes> Listar(FiltroOrdenes filtro);
    Task<Orden?> Consultar(int id);
    Task<Orden?> ParaEditar(int id);
    Task<Seguimiento?> Seguir(string codigo);
    Task Agregar(Orden orden, string autor);
    Task<bool> Guardar(Orden orden);
}

public class ItemPresupuesto : IValidatableObject
{
    [Required(ErrorMessage = "Describe la reparación."), MaxLength(120)]
    public string Descripcion { get; set; } = "";
    [Required(ErrorMessage = "Indica el valor."), Range(1, 999999999, ErrorMessage = "Ingresa un precio positivo en pesos.")]
    public int? Precio { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext contexto)
    {
        if (Catalogo.PrecioDe(Descripcion) is int tarifa && Precio != tarifa)
            yield return new ValidationResult("El precio debe coincidir con la tarifa del catálogo.", [nameof(Precio)]);
    }
}

public class NuevaOrden : IValidatableObject
{
    [Required(ErrorMessage = "Indica el vehículo y la patente."), MaxLength(100)]
    public string Vehiculo { get; set; } = "";
    [Required(ErrorMessage = "Describe el problema informado."), MaxLength(500)]
    public string Trabajo { get; set; } = "";
    [Required, MinLength(1, ErrorMessage = "Agrega una reparación."), MaxLength(30)]
    public List<ItemPresupuesto> Reparaciones { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext contexto)
    {
        if (Reparaciones.Any(r => r == null))
            yield return new ValidationResult("Revisa cada reparación.", [nameof(Reparaciones)]);
    }
}

public class ConVersion
{
    [Required(ErrorMessage = "Recarga la orden."), Length(8, 8, ErrorMessage = "Recarga la orden.")]
    public byte[] Version { get; set; } = [];
}

public class Autorizacion : ConVersion
{
    [Required(ErrorMessage = "Indica el nombre del cliente."), MaxLength(100)]
    public string Cliente { get; set; } = "";
    [Required(ErrorMessage = "Indica el teléfono."), MaxLength(30), Phone(ErrorMessage = "Revisa el teléfono.")]
    public string Contacto { get; set; } = "";
    [Required(ErrorMessage = "Indica la fecha prometida.")]
    public DateOnly? FechaPrometida { get; set; }
    [Required(ErrorMessage = "Selecciona el medio de autorización."),
        AllowedValues(Orden.Telefono, Orden.WhatsApp, Orden.Correo, Orden.Presencial, ErrorMessage = "Medio inválido.")]
    public string Medio { get; set; } = "";
    [AllowedValues(true, ErrorMessage = "Confirma la aceptación del presupuesto completo.")]
    public bool Aceptado { get; set; }
}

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

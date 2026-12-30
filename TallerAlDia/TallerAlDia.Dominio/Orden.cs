namespace TallerAlDia.Dominio;

public static class Roles
{
    public const string Encargado = "Encargado";
    public const string Tecnico = "Tecnico";
}

public class Orden
{
    public const string Recibida = "Recibida", EnReparacion = "En reparación",
        Lista = "Lista", Entregada = "Entregada";
    public const string Telefono = "Teléfono", WhatsApp = "WhatsApp",
        Correo = "Correo", Presencial = "Presencial";

    public int Id { get; private set; }
    public string Cliente { get; private set; } = "";
    public string? Contacto { get; private set; }
    public string? Codigo { get; private set; }
    public required string Vehiculo { get; init; }
    public required string Trabajo { get; init; }
    public required string Responsable { get; init; }
    public DateOnly? FechaPrometida { get; private set; }
    public string Estado { get; private set; } = Recibida;
    public byte[] Version { get; private set; } = [];
    public bool Autorizada { get; private set; }
    public int Movimientos { get; private set; }
    private readonly List<Evento> historial = [];
    private readonly List<Reparacion> reparaciones = [];
    public IReadOnlyCollection<Evento> Historial => historial.AsReadOnly();
    public IReadOnlyCollection<Reparacion> Reparaciones => reparaciones.AsReadOnly();
    public long Total => reparaciones.Sum(r => (long)r.Precio);
    public int Completadas => reparaciones.Count(r => r.Estado == Reparacion.Terminada);

    public void Presupuestar(string descripcion, int precio)
    {
        if (Id != 0 || Autorizada || string.IsNullOrWhiteSpace(descripcion) || precio <= 0)
            throw new ArgumentException("Revisa la reparación y su valor.");
        reparaciones.Add(new Reparacion(descripcion.Trim(), precio));
    }

    public void RegistrarAlta(string autor)
    {
        if (historial.Count != 0 || reparaciones.Count == 0) throw new InvalidOperationException();
        Registrar(autor, "Diagnóstico y presupuesto registrados");
    }

    public bool Autorizar(string cliente, string contacto, DateOnly fecha, string medio, string codigo, string autor)
    {
        if (Autorizada || Estado != Recibida || reparaciones.Count == 0 ||
            medio is not (Telefono or WhatsApp or Correo or Presencial)) return false;

        Cliente = cliente.Trim();
        Contacto = contacto.Trim();
        FechaPrometida = fecha;
        Codigo = codigo;
        Autorizada = true;
        Registrar(autor, $"Presupuesto autorizado por {medio}");
        return true;
    }

    public bool Avanzar(int reparacionId, string autor)
    {
        if (!Autorizada || Estado is Lista or Entregada) return false;
        var tarea = reparaciones.SingleOrDefault(r => r.Id == reparacionId);
        if (tarea == null || !tarea.Avanzar()) return false;
        Estado = Completadas == reparaciones.Count ? Lista : EnReparacion;
        Registrar(autor, $"{tarea.Descripcion} · {tarea.Estado}");
        return true;
    }

    public bool Entregar(string autor)
    {
        if (Estado != Lista || !Autorizada || Completadas != reparaciones.Count) return false;
        Estado = Entregada;
        Registrar(autor, "Vehículo entregado");
        return true;
    }

    private void Registrar(string autor, string accion)
    {
        // También cambia la versión de la orden cuando solo avanza una reparación.
        Movimientos++;
        historial.Add(new Evento { Autor = autor, Accion = accion });
    }
}

public class Reparacion
{
    public const string Pendiente = "Pendiente", EnCurso = "En curso", Terminada = "Terminada";
    public int Id { get; private set; }
    public int OrdenId { get; private set; }
    public string Descripcion { get; private set; }
    public int Precio { get; private set; }
    public string Estado { get; private set; } = Pendiente;

    internal Reparacion(string descripcion, int precio)
    {
        Descripcion = descripcion;
        Precio = precio;
    }

    internal bool Avanzar()
    {
        if (Estado == Terminada) return false;
        Estado = Estado == Pendiente ? EnCurso : Terminada;
        return true;
    }
}

public class Evento
{
    public int Id { get; private set; }
    public int OrdenId { get; init; }
    public required string Autor { get; init; }
    public required string Accion { get; init; }
    public DateTimeOffset Fecha { get; init; } = DateTimeOffset.UtcNow;
}

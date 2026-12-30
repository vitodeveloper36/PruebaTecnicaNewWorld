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
    public required string Cliente { get; init; }
    public required string Vehiculo { get; init; }
    public required string Trabajo { get; init; }
    public required string Responsable { get; init; }
    public required DateOnly FechaPrometida { get; init; }
    public string Estado { get; private set; } = Recibida;
    public byte[] Version { get; private set; } = [];
    public bool Autorizada { get; private set; }
    private readonly List<Evento> historial = [];
    public IReadOnlyCollection<Evento> Historial => historial.AsReadOnly();

    public void RegistrarAlta(string autor)
    {
        if (historial.Count != 0) throw new InvalidOperationException("Ya existe historial.");
        historial.Add(new Evento { Autor = autor });
    }

    public bool CambiarEstado(string estado, string autor)
    {
        if (estado is not (Recibida or EnReparacion or Lista or Entregada))
            throw new ArgumentException("Estado desconocido.", nameof(estado));
        if (Estado == estado) return false;
        Estado = estado;
        historial.Add(new Evento { Autor = autor, Accion = $"Estado cambiado a {estado}" });
        return true;
    }

    public bool Autorizar(string medio, string autor)
    {
        if (medio is not (Telefono or WhatsApp or Correo or Presencial))
            throw new ArgumentException("Medio desconocido.", nameof(medio));
        if (Autorizada) return false;
        Autorizada = true;
        historial.Add(new Evento { Autor = autor, Accion = $"Presupuesto autorizado por {medio}" });
        return true;
    }
}

public class Evento
{
    public int Id { get; private set; }
    public int OrdenId { get; init; }
    public required string Autor { get; init; }
    public string Accion { get; init; } = "Orden creada";
    public DateTimeOffset Fecha { get; init; } = DateTimeOffset.UtcNow;
}

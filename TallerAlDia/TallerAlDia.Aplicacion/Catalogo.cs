namespace TallerAlDia.Aplicacion;

public record Tarifa(string Descripcion, int Precio);

public static class Catalogo
{
    public static IReadOnlyDictionary<string, Tarifa[]> Trabajos { get; } = new Dictionary<string, Tarifa[]>
    {
        ["Frenos"] = [
            new("Cambiar pastillas delanteras", 65_000),
            new("Cambiar pastillas traseras", 60_000),
            new("Cambiar discos de freno", 130_000),
            new("Cambiar balatas traseras", 75_000),
            new("Cambiar líquido de frenos", 35_000),
            new("Reparar cáliper de freno", 55_000),
            new("Ajustar freno de mano", 20_000),
            new("Cambiar bomba de freno", 95_000),
            new("Cambiar sensor ABS", 55_000)
        ],
        ["Motor"] = [
            new("Cambiar bujías", 45_000),
            new("Cambiar bobinas de encendido", 95_000),
            new("Reemplazar correa de distribución", 220_000),
            new("Cambiar kit de cadena de distribución", 350_000),
            new("Reemplazar correa de accesorios", 55_000),
            new("Cambiar soporte de motor", 85_000),
            new("Cambiar junta de tapa de válvulas", 65_000),
            new("Reparar fuga de aceite", 75_000),
            new("Cambiar empaquetadura de culata", 480_000),
            new("Cambiar retén de cigüeñal", 145_000)
        ],
        ["Mantención"] = [
            new("Cambiar aceite y filtro de motor", 48_000),
            new("Cambiar filtro de aire", 18_000),
            new("Cambiar filtro de combustible", 29_000),
            new("Cambiar filtro de cabina", 20_000),
            new("Cambiar plumillas", 17_000),
            new("Realizar diagnóstico con escáner", 25_000)
        ],
        ["Refrigeración"] = [
            new("Cambiar radiador", 165_000),
            new("Cambiar bomba de agua", 115_000),
            new("Cambiar termostato", 55_000),
            new("Renovar refrigerante", 35_000),
            new("Cambiar manguera de radiador", 32_000),
            new("Reparar electroventilador", 75_000),
            new("Cambiar depósito de refrigerante", 43_000)
        ],
        ["Suspensión y dirección"] = [
            new("Cambiar amortiguadores delanteros", 220_000),
            new("Cambiar amortiguadores traseros", 165_000),
            new("Cambiar cazoletas", 85_000),
            new("Cambiar rótulas", 75_000),
            new("Cambiar terminales de dirección", 65_000),
            new("Cambiar bieletas", 55_000),
            new("Cambiar bujes de bandeja", 60_000),
            new("Cambiar bandejas de suspensión", 145_000),
            new("Reparar cremallera de dirección", 245_000),
            new("Cambiar bomba de dirección hidráulica", 160_000)
        ],
        ["Ruedas y neumáticos"] = [
            new("Alinear dirección", 28_000),
            new("Balancear ruedas", 24_000),
            new("Rotar neumáticos", 15_000),
            new("Cambiar neumáticos", 320_000),
            new("Reparar pinchazo", 10_000),
            new("Cambiar rodamiento de rueda", 80_000),
            new("Cambiar válvula de neumático", 7_000)
        ],
        ["Transmisión y embrague"] = [
            new("Cambiar kit de embrague", 320_000),
            new("Cambiar cilindro de embrague", 90_000),
            new("Cambiar aceite de caja manual", 48_000),
            new("Cambiar fluido de caja automática", 135_000),
            new("Cambiar homocinética", 95_000),
            new("Cambiar fuelle de semieje", 45_000),
            new("Cambiar soporte de caja", 85_000),
            new("Cambiar retén de caja", 70_000)
        ],
        ["Electricidad e iluminación"] = [
            new("Cambiar batería", 95_000),
            new("Reparar alternador", 105_000),
            new("Reparar motor de partida", 85_000),
            new("Cambiar fusibles", 8_000),
            new("Cambiar ampolletas", 12_000),
            new("Reparar alzavidrios", 65_000),
            new("Reparar cierre centralizado", 65_000),
            new("Reparar cableado", 45_000),
            new("Cambiar interruptor de luces de freno", 25_000)
        ],
        ["Inyección y escape"] = [
            new("Limpiar inyectores", 60_000),
            new("Cambiar inyector", 110_000),
            new("Cambiar bomba de combustible", 115_000),
            new("Limpiar cuerpo de aceleración", 40_000),
            new("Cambiar sonda lambda", 85_000),
            new("Reparar fuga de escape", 45_000),
            new("Cambiar silenciador", 90_000),
            new("Cambiar sensor de flujo de aire", 75_000)
        ],
        ["Climatización"] = [
            new("Revisar fugas del aire acondicionado", 30_000),
            new("Recargar aire acondicionado", 55_000),
            new("Cambiar compresor de aire acondicionado", 285_000),
            new("Cambiar condensador", 155_000),
            new("Reparar ventilador de cabina", 65_000),
            new("Cambiar radiador de calefacción", 155_000)
        ]
    };

    private static readonly Dictionary<string, int> Precios = Trabajos.Values
        .SelectMany(grupo => grupo)
        .ToDictionary(t => t.Descripcion, t => t.Precio, StringComparer.OrdinalIgnoreCase);

    public static int? PrecioDe(string? descripcion) =>
        Precios.TryGetValue(descripcion?.Trim() ?? "", out var precio) ? precio : null;
}

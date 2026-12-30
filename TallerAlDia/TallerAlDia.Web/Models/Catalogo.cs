namespace TallerAlDia.Web.Models;

public static class Catalogo
{
    public static IReadOnlyDictionary<string, string[]> Trabajos { get; } = new Dictionary<string, string[]>
    {
        ["Frenos"] = [
            "Cambiar pastillas delanteras", "Cambiar pastillas traseras", "Cambiar discos de freno",
            "Cambiar balatas traseras", "Cambiar líquido de frenos", "Reparar cáliper de freno",
            "Ajustar freno de mano", "Cambiar bomba de freno", "Cambiar sensor ABS"
        ],
        ["Motor"] = [
            "Cambiar bujías", "Cambiar bobinas de encendido", "Reemplazar correa de distribución",
            "Cambiar kit de cadena de distribución", "Reemplazar correa de accesorios",
            "Cambiar soporte de motor", "Cambiar junta de tapa de válvulas",
            "Reparar fuga de aceite", "Cambiar empaquetadura de culata", "Cambiar retén de cigüeñal"
        ],
        ["Mantención"] = [
            "Cambiar aceite y filtro de motor", "Cambiar filtro de aire", "Cambiar filtro de combustible",
            "Cambiar filtro de cabina", "Cambiar plumillas", "Realizar diagnóstico con escáner"
        ],
        ["Refrigeración"] = [
            "Cambiar radiador", "Cambiar bomba de agua", "Cambiar termostato", "Renovar refrigerante",
            "Cambiar manguera de radiador", "Reparar electroventilador", "Cambiar depósito de refrigerante"
        ],
        ["Suspensión y dirección"] = [
            "Cambiar amortiguadores delanteros", "Cambiar amortiguadores traseros", "Cambiar cazoletas",
            "Cambiar rótulas", "Cambiar terminales de dirección", "Cambiar bieletas", "Cambiar bujes de bandeja",
            "Cambiar bandejas de suspensión", "Reparar cremallera de dirección", "Cambiar bomba de dirección hidráulica"
        ],
        ["Ruedas y neumáticos"] = [
            "Alinear dirección", "Balancear ruedas", "Rotar neumáticos", "Cambiar neumáticos",
            "Reparar pinchazo", "Cambiar rodamiento de rueda", "Cambiar válvula de neumático"
        ],
        ["Transmisión y embrague"] = [
            "Cambiar kit de embrague", "Cambiar cilindro de embrague", "Cambiar aceite de caja manual",
            "Cambiar fluido de caja automática", "Cambiar homocinética", "Cambiar fuelle de semieje",
            "Cambiar soporte de caja", "Cambiar retén de caja"
        ],
        ["Electricidad e iluminación"] = [
            "Cambiar batería", "Reparar alternador", "Reparar motor de partida", "Cambiar fusibles",
            "Cambiar ampolletas", "Reparar alzavidrios", "Reparar cierre centralizado",
            "Reparar cableado", "Cambiar interruptor de luces de freno"
        ],
        ["Inyección y escape"] = [
            "Limpiar inyectores", "Cambiar inyector", "Cambiar bomba de combustible", "Limpiar cuerpo de aceleración",
            "Cambiar sonda lambda", "Reparar fuga de escape", "Cambiar silenciador", "Cambiar sensor de flujo de aire"
        ],
        ["Climatización"] = [
            "Revisar fugas del aire acondicionado", "Recargar aire acondicionado", "Cambiar compresor de aire acondicionado",
            "Cambiar condensador", "Reparar ventilador de cabina", "Cambiar radiador de calefacción"
        ]
    };
}

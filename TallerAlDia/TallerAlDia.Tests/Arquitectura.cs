using TallerAlDia.Aplicacion;

namespace TallerAlDia.Tests;

public class Arquitectura
{
    [Fact]
    public void ElNucleoSoloDependeDeDotNetYDominio()
    {
        var dominio = typeof(Orden).Assembly;
        var aplicacion = typeof(GestionOrdenes).Assembly;
        Assert.NotEqual(dominio, aplicacion);
        foreach (var capa in new[] { dominio, aplicacion })
        {
            Assert.All(capa.GetReferencedAssemblies(), referencia =>
                Assert.True(referencia.Name!.StartsWith("System.", StringComparison.Ordinal)
                    || (capa == aplicacion && referencia.Name == dominio.GetName().Name),
                    $"{capa.GetName().Name} depende de {referencia.Name}"));
        }
    }

    [Fact]
    public void LaOrdenEvitaEventosDuplicadosYRechazaEstadosDesconocidos()
    {
        var orden = new Orden {
            Cliente = "Laura", Vehiculo = "Kia", Trabajo = "Frenos", Responsable = "Daniel",
            FechaPrometida = new DateOnly(2027, 1, 5)
        };
        Assert.True(orden.CambiarEstado(Orden.Lista, "tecnico"));
        Assert.False(orden.CambiarEstado(Orden.Lista, "tecnico"));
        Assert.True(orden.Autorizar(Orden.Telefono, "encargado"));
        Assert.False(orden.Autorizar(Orden.Correo, "encargado"));
        Assert.Throws<ArgumentException>(() => orden.CambiarEstado("Otro", "tecnico"));
        Assert.Equal(Orden.Lista, orden.Estado);
        Assert.Equal(2, orden.Historial.Count);
    }
}

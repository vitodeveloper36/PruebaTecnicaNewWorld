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
    public void NoHayEntregaSinPresupuestoAceptadoNiReparacionesTerminadas()
    {
        var orden = new Orden { Vehiculo = "Kia", Trabajo = "Frenos", Responsable = "Daniel" };
        orden.Presupuestar("Discos", 65000);
        Assert.False(orden.Avanzar(0, "tecnico"));
        Assert.False(orden.Entregar("encargado"));
        Assert.True(orden.Autorizar("Ana", "987654321", new DateOnly(2027,1,5), Orden.Telefono, "ABC", "encargado"));
        Assert.Throws<ArgumentException>(() => orden.Presupuestar("Extra", 1000));
        Assert.False(orden.Entregar("encargado"));
        Assert.True(orden.Avanzar(0, "tecnico"));
        Assert.True(orden.Avanzar(0, "tecnico"));
        Assert.False(orden.Avanzar(0, "tecnico"));
        Assert.True(orden.Entregar("encargado"));
        Assert.False(orden.Entregar("encargado"));
    }
}

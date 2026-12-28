# Taller al día

El encargado de un taller necesita saber qué vehículo debe entregar, quién está a cargo y si el cliente autorizó el presupuesto. La API y la web comparten un proceso ASP.NET Core 10. Las pruebas de integración están en tests/TallerAlDia.Tests.

Con SDK .NET 10, ejecutar desde la raíz:

```sh
dotnet run --project src/TallerAlDia
```

Comprobar http://localhost:5086/api/salud.

## Uso de IA

Skydive ayudó a preparar el plan inicial. Codex participa en la implementación, las pruebas y la documentación. La propuesta inicial incluía PostgreSQL y Docker. Al revisar la consigna y el entorno, Víctor eligió SQL Server local para aprovechar la instalación existente y probar contra el mismo motor.

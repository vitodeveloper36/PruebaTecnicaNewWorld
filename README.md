# Taller al día

**En desarrollo.** El plan abarca tres jornadas, del 28 al 30 de diciembre de 2026. Tengo previsto dejar el MVP listo el **30 de diciembre de 2026**.

El encargado de un taller necesita saber qué vehículo debe entregar, quién está a cargo y si el cliente autorizó el presupuesto. La API y la web comparten un proceso ASP.NET Core 10. Las pruebas de integración están en tests/TallerAlDia.Tests.

Con SDK .NET 10, ejecutar desde la raíz:

```sh
dotnet run --project src/TallerAlDia
```

Comprobar http://localhost:5086/api/salud.

## Ejecución local y pruebas

Usa Windows con SDK .NET 10 y SQL Server en localhost con autenticación integrada y permiso de creación de bases. Para otra instancia configura ConnectionStrings__Taller en el entorno con una base exclusiva y TALLER_SQL_TEST para el servidor de pruebas. El perfil de desarrollo aplica migraciones y carga datos de ejemplo si la tabla de usuarios está vacía. Usa las cuentas de demostración solo en local.

Ejecuta `dotnet test` desde la raíz. Cada grupo crea una base TallerAlDia_Test con sufijo aleatorio y elimina su propia base al terminar. La prueba de fallo restringe las inserciones del historial únicamente en esa base.

## Probar la API del día 1

Con el servidor en marcha, abre otra ventana de PowerShell. Elige `encargado` o `tecnico`. Ambos usan la clave de demostración `Taller!2026`. La sesión se conserva en una cookie HTTP. La interfaz web queda para el siguiente incremento.

```powershell
$api = 'http://localhost:5086/api'
Invoke-RestMethod "$api/sesion" -Method Post -ContentType application/json -Body '{"usuario":"tecnico","clave":"Taller!2026"}' -SessionVariable taller
Invoke-RestMethod "$api/ordenes/1" -WebSession $taller | ConvertTo-Json -Depth 4
$datos = @{ cliente='Elena Paz'; vehiculo='Suzuki Swift'; trabajo='Cambio de aceite'; responsable='Daniel'; fechaPrometida='2027-01-04' }
$orden = Invoke-RestMethod "$api/ordenes" -WebSession $taller -Method Post -ContentType application/json -Body ($datos | ConvertTo-Json)
Invoke-RestMethod "$api/ordenes/$($orden.id)" -WebSession $taller | ConvertTo-Json -Depth 4
Invoke-RestMethod "$api/sesion" -Method Delete -WebSession $taller
```

El alta devuelve 201 y la dirección de consulta. El servidor determina el autor desde la sesión y crea la orden sin autorización. Al fallar la segunda escritura, se descarta la transacción completa. Las respuestas de error incluyen status, title y errors.

| Punto del núcleo | Dónde se demuestra en este incremento |
|---|---|
| 1. Transacción | src/TallerAlDia/Ordenes.cs y pruebas AltaYConsultaConAutorDeSesion y FalloDelHistorialRevierteLaOrden |
| 4. Validación | Errores.cs, Program.cs y pruebas ErrorUniforme y RechazaAnonimosYDatosIncompletos |
| 5. Sesión con dos roles | Acceso.cs y SesionConRolYSalida. Queda pendiente la acción exclusiva y el 403 |
| 6 y 8. Migración y arranque | Migrations, Datos.cs y MigracionYDatosNoSeDuplican |
| 7. Integración SQL Server | tests/TallerAlDia.Tests/Servidor.cs |

Quedan pendientes la concurrencia, el listado con medición SQL, la autorización exclusiva, la web y el manual.

## Uso de IA

Usé Claude y ChatGPT para investigar y resolver dudas, y Codex para desarrollar la API, las pruebas y el README. Codex me sugirió PostgreSQL con Docker, pero elegí SQL Server porque ya lo tenía instalado.

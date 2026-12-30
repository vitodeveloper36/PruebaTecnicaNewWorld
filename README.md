# Taller al día

**En desarrollo · Fecha prevista de finalización del MVP: 30 de diciembre de 2026.**

El encargado de un taller necesita saber qué vehículo debe entregar, quién está a cargo y si el cliente autorizó el presupuesto. La API y la web comparten un proceso ASP.NET Core 10. Las pruebas de integración están en TallerAlDia/TallerAlDia.Tests.

## Plan de desarrollo en tres jornadas

### Día 1 · 28 de diciembre — Completado

Preparé la API en .NET 10 y creé las tablas de usuarios, órdenes e historial mediante una migración de EF Core en SQL Server. El encargado y el técnico ya pueden iniciar sesión, crear una orden y consultar su historial desde la API.

Pasaron las **8 pruebas de integración de esta jornada**. Una de ellas provoca un fallo al guardar el historial y comprueba que tampoco se guarde la orden. También verifiqué que repetir la carga inicial no duplique usuarios ni órdenes.

### Día 2 · 29 de diciembre — Planificado

Conectaré la interfaz web a la API para consultar pendientes, filtrar por responsable y autorización, ordenar por fecha prometida y actualizar estados. Solo el encargado podrá registrar la autorización del cliente.

Comprobaré que la API rechace esa acción si la intenta un técnico (403) y que, si dos personas editan la misma versión de una orden, la segunda reciba un aviso de conflicto (409) sin sobrescribir el primer cambio. Compararé las consultas SQL al listar 1 y 50 órdenes para verificar que no se ejecute una consulta adicional por cada fila.

### Día 3 · 30 de diciembre — Planificado

Probaré el arranque con un solo comando desde una copia limpia del repositorio y una base nueva. Repetiré las pruebas de integración y revisaré el flujo completo con ambos roles.

Completaré el manual con capturas reales y el README con las decisiones técnicas y las pruebas de cada requisito.

## Clean Architecture

La solución TallerAlDia.slnx agrupa cinco proyectos en la carpeta TallerAlDia.

| Proyecto | Responsabilidad |
|---|---|
| TallerAlDia.Dominio | Orden, eventos y reglas de estado y autorización. Solo depende de .NET. |
| TallerAlDia.Aplicacion | GestionOrdenes coordina los casos de uso, valida el rol y comprueba la versión. Define IRepositorioOrdenes e IAcceso. Depende de Dominio. |
| TallerAlDia.Infraestructura | Implementa esos contratos con EF Core, SQL Server y verificación de contraseñas. Contiene las migraciones y la carga inicial. |
| TallerAlDia.Web | Expone la API, administra la sesión y convierte resultados en respuestas HTTP. Program.cs conecta los servicios con sus implementaciones. |
| TallerAlDia.Tests | Comprueba la independencia del núcleo, las reglas y el comportamiento HTTP con SQL Server. |

Al cambiar un estado, el controlador entrega los datos a GestionOrdenes. La aplicación consulta la orden a través del contrato y compara la versión leída. La orden registra el cambio en su historial. El repositorio guarda ambos cambios juntos y SQL Server verifica la versión de nuevo en la escritura. Si otra sesión ya guardó, la API devuelve 409.

## Arranque

Con SDK .NET 10, ejecutar desde la raíz:

```sh
dotnet run --project TallerAlDia/TallerAlDia.Web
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
| 1. Transacción | TallerAlDia/TallerAlDia.Infraestructura/RepositorioOrdenes.cs y pruebas AltaYConsultaConAutorDeSesion y FalloDelHistorialRevierteLaOrden |
| 4. Validación | Errores.cs, Program.cs y pruebas ErrorUniforme y RechazaAnonimosYDatosIncompletos |
| 5. Sesión con dos roles | Acceso.cs y SesionConRolYSalida. Queda pendiente la acción exclusiva y el 403 |
| 6 y 8. Migración y arranque | Migrations, Datos.cs y MigracionYDatosNoSeDuplican |
| 7. Integración SQL Server | TallerAlDia/TallerAlDia.Tests/Servidor.cs |

## Uso de IA

Usé Claude y ChatGPT para investigar y resolver dudas, y Codex para desarrollar la API, las pruebas y el README. Codex me sugirió PostgreSQL con Docker, pero elegí SQL Server porque ya lo tenía instalado.

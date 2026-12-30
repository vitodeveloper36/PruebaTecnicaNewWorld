# Taller al día

**En desarrollo · Fecha prevista de finalización del MVP: 30 de diciembre de 2026.**

El encargado de un taller necesita saber qué vehículo debe entregar, quién está a cargo y si el cliente autorizó el presupuesto. La API y la web comparten un proceso ASP.NET Core 10. Las pruebas de integración están en TallerAlDia/TallerAlDia.Tests.

## Plan de desarrollo en tres jornadas

### Día 1 · 28 de diciembre — Completado

Preparé la API en .NET 10 y creé las tablas de usuarios, órdenes e historial mediante una migración de EF Core en SQL Server. La primera versión incluyó sesiones, alta de órdenes e historial desde la API.

Pasaron las **8 pruebas de integración de esta jornada**. Una de ellas provoca un fallo al guardar el historial y comprueba que tampoco se guarde la orden. También verifiqué que repetir la carga inicial no duplique usuarios ni órdenes.

### Día 2 · Completado el 30 de diciembre

Implementé la web con ASP.NET Core MVC y vistas Razor. Los dos perfiles comparten el historial y el listado paginado. Cada uno dispone de acciones distintas.

1. El técnico inicia un diagnóstico con vehículo, patente y síntomas. Puede escoger varios trabajos del [catálogo de 80 reparaciones](REPARACIONES.md) o escribir otros. Cada selección carga su tarifa fija de demostración en pesos chilenos. El técnico ingresa el precio solo para trabajos fuera del catálogo y envía el presupuesto a recepción. Las tarifas se definen en `TallerAlDia/TallerAlDia.Aplicacion/Catalogo.cs` y las órdenes guardan el precio vigente al crearse.
2. El encargado registra el nombre del cliente, teléfono, fecha prometida y medio de aceptación. La autorización abarca el presupuesto completo. La aplicación genera un código de seguimiento de 20 caracteres para entregar al cliente.
3. El técnico inicia y termina cada reparación. El avance corresponde a las reparaciones terminadas sobre el total. Cuando terminan todas, la orden queda lista y el encargado puede registrar la entrega.
4. El cliente consulta [Seguimiento](http://localhost:5086/seguimiento) sin iniciar sesión. El código permite ver las reparaciones, importes, avance y fecha. Debe compartirse solo con el cliente. La dirección local solo funciona en el equipo que ejecuta la aplicación.

Las órdenes anteriores sin desglose conservan su historial. El MVP no contempla aprobación parcial, cobros ni avisos automáticos.

La prueba de permisos devuelve 403 para el técnico. Si dos personas modifican la misma versión, la segunda recibe 409 y puede recargar la ficha. El listado ejecuta dos sentencias SQL tanto con una orden como con 50, una para el total y otra para la página.

### Día 3 · 30 de diciembre — Planificado

Probaré el arranque con un solo comando desde una copia limpia del repositorio y una base nueva. Repetiré las pruebas de integración y revisaré el flujo completo con ambos roles.

Completaré el manual con capturas reales y el README con las decisiones técnicas y las pruebas de cada requisito.

## MVC y Clean Architecture

La solución TallerAlDia.slnx agrupa cinco proyectos en la carpeta TallerAlDia.

| Proyecto | Responsabilidad |
|---|---|
| TallerAlDia.Dominio | Orden, eventos y reglas de estado y autorización. Solo depende de .NET. |
| TallerAlDia.Aplicacion | GestionOrdenes coordina los casos de uso, valida el rol y comprueba la versión. Define IRepositorioOrdenes e IAcceso. Depende de Dominio. |
| TallerAlDia.Infraestructura | Implementa esos contratos con EF Core, SQL Server y verificación de contraseñas. Contiene las migraciones y la carga inicial. |
| TallerAlDia.Web | Controllers gestiona las solicitudes MVC, Models prepara los datos y Views genera el HTML con Razor. Controllers/Api expone la API REST. Ambos usan los mismos casos de uso y la misma sesión. Program.cs conecta los servicios con sus implementaciones. |
| TallerAlDia.Tests | Comprueba la independencia del núcleo, las reglas y el comportamiento HTTP con SQL Server. |

Al cambiar un estado, el controlador entrega los datos a GestionOrdenes. La aplicación consulta la orden a través del contrato y compara la versión leída. La orden registra el cambio en su historial. El repositorio guarda ambos cambios juntos y SQL Server verifica la versión de nuevo en la escritura. Si otra sesión ya guardó, la API devuelve 409.

## Arranque

Con SDK .NET 10, ejecutar desde la raíz:

```sh
dotnet run --project TallerAlDia/TallerAlDia.Web
```

Abre [Taller al día](http://localhost:5086/). Usa `encargado` o `tecnico` con la contraseña local `Taller!2026`. El estado del servicio se consulta en [/api/salud](http://localhost:5086/api/salud).

## Ejecución local y pruebas

Usa Windows con SDK .NET 10 y SQL Server en localhost con autenticación integrada y permiso de creación de bases. Para otra instancia configura ConnectionStrings__Taller en el entorno con una base exclusiva y TALLER_SQL_TEST para el servidor de pruebas. El perfil de desarrollo aplica migraciones y carga datos de ejemplo si la tabla de usuarios está vacía. Usa las cuentas de demostración solo en local.

Ejecuta `dotnet test` desde la raíz. Cada grupo de integración crea una base TallerAlDia_Test con sufijo aleatorio y elimina su propia base al terminar. La prueba de fallo restringe las inserciones del historial únicamente en esa base.

## API REST

Inicia sesión con `POST /api/sesion` enviando usuario y clave en JSON. Conserva la cookie en las siguientes peticiones. Ambas cuentas pueden consultar `GET /api/ordenes` y `GET /api/ordenes/{id}`. Usa el campo `version` de la consulta más reciente para cada modificación.

| Rol | Operación | Datos del cuerpo JSON |
|---|---|---|
| Técnico | POST /api/ordenes | vehiculo, trabajo, reparaciones (lista con descripcion y precio) |
| Encargado | PUT /api/ordenes/{id}/autorizacion | cliente, contacto, fechaPrometida, medio, aceptado, version |
| Técnico | POST /api/ordenes/{id}/reparaciones/{tarea}/avanzar | version |
| Encargado | PUT /api/ordenes/{id}/entrega | version |

La creación guarda la orden, sus reparaciones y el historial en una transacción. Si falla el registro del evento, se revierten las demás escrituras.

| Punto del núcleo | Dónde se demuestra en este incremento |
|---|---|
| 1. Transacción | TallerAlDia/TallerAlDia.Infraestructura/RepositorioOrdenes.cs y pruebas AltaYConsultaConAutorDeSesion y FalloDelHistorialRevierteLaOrden |
| 2. Concurrencia | Orden.Version, GestionOrdenes.Modificar y SegundaEdicionDevuelve409YConservaElPrimerCambio |
| 3. Listado | RepositorioOrdenes.Listar, FiltraOrdenaPorFechaDesempataPorIdYPagina y DosSentenciasIndependientesDelNumeroDeFilas |
| 4. Validación | Errores.cs, Program.cs y pruebas ErrorUniforme y RechazaAnonimosYDatosIncompletos |
| 5. Sesión con dos roles | SesionConRolYSalida, SoloEncargadoAutorizaYRegistraMedioAutorYFecha y LasVistasMuestranPermisosYRecuperacionDelConflicto |
| 6 y 8. Migración y arranque | Migrations, Datos.cs y MigracionYDatosNoSeDuplican |
| 7. Integración SQL Server | TallerAlDia/TallerAlDia.Tests/Servidor.cs |

## Uso de IA

Usé Claude y ChatGPT para investigar y resolver dudas, y Codex para desarrollar la API, la web MVC, la separación por capas, las pruebas y el README. Codex me sugirió PostgreSQL con Docker, pero elegí SQL Server porque ya lo tenía instalado.

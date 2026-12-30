# Taller al día

Taller al día centraliza el trabajo de un taller mecánico. Permite saber qué vehículos esperan aprobación, qué reparaciones siguen pendientes y cuáles están listos para entregar. El cliente puede consultar el avance con un código privado.

[Manual de usuario con capturas reales](MANUAL.md) · [Catálogo de reparaciones y tarifas](REPARACIONES.md)

## Alcance del MVP

| Perfil | Qué puede hacer |
|---|---|
| Técnico | Crear diagnósticos, seleccionar trabajos del catálogo, agregar trabajos manuales e iniciar o terminar reparaciones autorizadas. |
| Encargado | Buscar y filtrar órdenes, registrar la aceptación del presupuesto completo, compartir el código de seguimiento y confirmar la entrega. |
| Cliente | Consultar sin cuenta la fecha prometida, los trabajos, sus precios y el avance, mediante el código entregado por el taller. |

El listado ofrece búsqueda, filtros, orden por fecha prometida y paginación en el servidor. El catálogo contiene 80 reparaciones con tarifas fijas de demostración en pesos chilenos. La orden conserva cada precio al momento de su creación. La entrega se habilita cuando todas las reparaciones están terminadas.

Quedan fuera del MVP la aprobación parcial, los cobros, la facturación, los avisos automáticos y las integraciones externas. Las órdenes anteriores sin desglose conservan su historial.

## Arranque

**Requisitos.** Windows, SDK de .NET 10 o posterior compatible con `net10.0`, y SQL Server en ejecución. Por defecto, la aplicación usa `localhost` con autenticación integrada de Windows. La cuenta que ejecuta la aplicación debe poder crear la base y aplicar migraciones.

Ejecuta este comando desde la raíz del repositorio.

```sh
dotnet run --project TallerAlDia/TallerAlDia.Web
```

Abre [Taller al día](http://localhost:5086/). El perfil de desarrollo aplica las migraciones al arrancar. Si la base está vacía, crea las dos cuentas de prueba y un diagnóstico de ejemplo con dos reparaciones.

| Usuario local | Contraseña de demostración |
|---|---|
| `tecnico` | `Taller!2026` |
| `encargado` | `Taller!2026` |

Si usas otra instancia, configura `ConnectionStrings__Taller` antes de arrancar. El siguiente ejemplo usa SQL Server Express local con autenticación integrada.

```powershell
$env:ConnectionStrings__Taller = 'Server=localhost\SQLEXPRESS;Database=TallerAlDia;Integrated Security=True;TrustServerCertificate=True'
dotnet run --project TallerAlDia/TallerAlDia.Web
```

Estos perfiles y cuentas están pensados para la demostración local. La dirección `localhost` se abre en el equipo que ejecuta la app. La [ruta de salud](http://localhost:5086/api/salud) devuelve `{"estado":"activo"}` cuando la aplicación está en marcha.

## Arquitectura

ASP.NET Core MVC con vistas Razor y una API REST en el mismo proceso. La API y las vistas comparten los casos de uso, la validación y las reglas de permisos.

| Proyecto | Responsabilidad |
|---|---|
| [Dominio](TallerAlDia/TallerAlDia.Dominio/) | Orden, reparaciones e historial. Define las transiciones y las condiciones para entregar un vehículo. |
| [Aplicación](TallerAlDia/TallerAlDia.Aplicacion/) | Casos de uso, contratos y tarifas del catálogo. Comprueba los permisos y la versión de la orden antes de cambiarla. |
| [Infraestructura](TallerAlDia/TallerAlDia.Infraestructura/) | Implementa los contratos con EF Core y SQL Server. Contiene el repositorio, las migraciones y las cuentas de demostración. |
| [Web](TallerAlDia/TallerAlDia.Web/) | Controladores MVC y REST, sesión por cookie, vistas Razor y composición de dependencias. |
| [Pruebas](TallerAlDia/TallerAlDia.Tests/) | Comprueba el dominio, las dependencias y los flujos HTTP y MVC contra SQL Server. |

**Decisiones técnicas**

- SQL Server mantiene una columna `rowversion` en la orden. La aplicación compara la versión que trae la solicitud y EF Core vuelve a verificarla al guardar. Un cambio concurrente devuelve `409` y la ficha permite recargar la orden.
- La creación de la orden, sus reparaciones y su historial usa una sola transacción. Si falla la escritura del historial, se revierte el alta.
- El listado hace dos consultas SQL por solicitud. Una cuenta los resultados y la otra trae la página con su proyección de datos. La fecha prometida y el identificador dan un orden estable.
- El código de seguimiento generado al autorizar permite consultar solamente el estado de la orden, la fecha y el detalle de los trabajos. La consulta del cliente omite el nombre, el teléfono y la patente.

## Pruebas

```sh
dotnet test -c Release
```

Las pruebas usan SQL Server, el mismo motor que la aplicación. Por defecto se conectan a `localhost` mediante autenticación integrada. Si usas otra instancia, define `TALLER_SQL_TEST` con la cadena de conexión a esa instancia. Cada grupo de integración crea su propia base `TallerAlDia_Test_*` y la elimina al terminar. La cuenta necesita permiso para crear y eliminar esas bases de prueba.

En la revisión del día 3 pasaron **21 pruebas**. El listado ejecutó **dos sentencias SQL con 1 y con 50 órdenes**.

## Dónde se demuestra cada requisito del reto

| Requisito | Evidencia |
|---|---|
| 1. Transacción con reversión | [RepositorioOrdenes](TallerAlDia/TallerAlDia.Infraestructura/RepositorioOrdenes.cs) guarda el alta. `FalloDelHistorialRevierteLaOrden` provoca un fallo en la escritura del historial y comprueba la reversión en [Ordenes.cs](TallerAlDia/TallerAlDia.Tests/Ordenes.cs). |
| 2. Concurrencia optimista | [GestionOrdenes](TallerAlDia/TallerAlDia.Aplicacion/GestionOrdenes.cs) compara la versión. `SegundaEdicionDevuelve409YConservaElPrimerCambio` verifica el 409 en [Cambios.cs](TallerAlDia/TallerAlDia.Tests/Cambios.cs). |
| 3. Listado paginado, filtrado y ordenado | `FiltraOrdenaPorFechaDesempataPorIdYPagina` y `DosSentenciasIndependientesDelNumeroDeFilas` prueban el listado en [Listado.cs](TallerAlDia/TallerAlDia.Tests/Listado.cs). |
| 4. Validación consistente | [Errores.cs](TallerAlDia/TallerAlDia.Web/Errores.cs) y [Program.cs](TallerAlDia/TallerAlDia.Web/Program.cs) aplican el formato de error y el detalle por campo. Véanse `ErrorUniforme` en [Acceso.cs](TallerAlDia/TallerAlDia.Tests/Acceso.cs) y `RechazaAnonimosYDatosIncompletos` en [Ordenes.cs](TallerAlDia/TallerAlDia.Tests/Ordenes.cs). |
| 5. Dos roles y operación exclusiva | `SesionConRolYSalida` comprueba ambas cuentas. `SoloEncargadoAutorizaYRegistraMedioAutorYFecha` comprueba el 403 para el técnico en [Cambios.cs](TallerAlDia/TallerAlDia.Tests/Cambios.cs). |
| 6. Migraciones versionadas | Las [migraciones](TallerAlDia/TallerAlDia.Infraestructura/Migrations/) crean el esquema inicial, la versión de orden y el desglose de reparaciones. |
| 7. Pruebas con el mismo motor | [Servidor.cs](TallerAlDia/TallerAlDia.Tests/Servidor.cs) configura la aplicación de pruebas con SQL Server y una base independiente por grupo. |
| 8. Un comando con datos y usuarios de prueba | El [comando de arranque](#arranque) aplica las migraciones y carga el ejemplo. `MigracionYDatosNoSeDuplican` verifica la carga en [Servidor.cs](TallerAlDia/TallerAlDia.Tests/Servidor.cs). |

## API REST

Inicia sesión con `POST /api/sesion` enviando `usuario` y `clave` en JSON. Conserva la cookie en las solicitudes siguientes. Ambos roles pueden consultar `GET /api/ordenes` y `GET /api/ordenes/{id}`. Para modificar una orden, utiliza el campo `version` devuelto por la consulta más reciente.

| Rol | Operación | Campos JSON |
|---|---|---|
| Técnico | `POST /api/ordenes` | `vehiculo`, `trabajo`, `reparaciones` con `descripcion` y `precio` por trabajo. |
| Encargado | `PUT /api/ordenes/{id}/autorizacion` | `cliente`, `contacto`, `fechaPrometida`, `medio`, `aceptado`, `version`. |
| Técnico | `POST /api/ordenes/{id}/reparaciones/{tarea}/avanzar` | `version`. |
| Encargado | `PUT /api/ordenes/{id}/entrega` | `version`. |

## Desarrollo en tres jornadas

| Jornada | Resultado |
|---|---|
| Día 1 | API, sesiones, migración inicial, carga de ejemplo y altas con historial en una transacción. |
| Día 2 | Concurrencia, permisos, listado paginado, web MVC, tarifas de catálogo y seguimiento de reparaciones. |
| Día 3 | Verificación sobre una base nueva, recorrido en navegador de los tres perfiles, manual con capturas y documentación de la entrega. |

## Uso de IA

Usé Codex como guía y ayuda. Al probar la primera versión, vi que el técnico y el encargado tenían las mismas acciones. Le pedí a Codex ajustar el flujo al trabajo del taller. El técnico prepara el presupuesto y marca el avance de cada reparación, el encargado registra los datos y la aprobación del cliente, y el cliente consulta el progreso con un código.

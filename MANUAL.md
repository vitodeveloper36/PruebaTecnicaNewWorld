# Manual de usuario · Taller al día

Taller al día ayuda a un taller mecánico a preparar presupuestos, registrar la aprobación del cliente y seguir cada reparación hasta la entrega del vehículo.

Este manual usa capturas de la aplicación en funcionamiento con datos ficticios. El ejemplo muestra un Mazda 3 con dos reparaciones por $110.000 CLP.

## 1. Entrar a la aplicación

En la demostración local, abre [Taller al día](http://localhost:5086/). Si la aplicación aún no está abierta, sigue las instrucciones de [arranque](README.md#arranque).

| Perfil | Usuario de demostración | Qué puede hacer |
|---|---|---|
| Técnico | `tecnico` | Crear un diagnóstico, preparar el presupuesto e iniciar o terminar cada reparación. |
| Encargado | `encargado` | Buscar órdenes, registrar la aceptación, entregar el código de seguimiento y confirmar la entrega. |
| Cliente | Sin cuenta | Consultar el estado de su vehículo con el código que le entrega el taller. |

La contraseña de demostración de las dos cuentas del taller es `Taller!2026`. Escribe tu usuario y contraseña y pulsa **Ingresar**. Para cambiar de perfil en el mismo navegador, usa **Salir** y entra con la otra cuenta.

![Inicio de sesión con los campos Usuario y Contraseña y el enlace de consulta para clientes](docs/capturas/01-inicio.png)

## 2. Crear el diagnóstico y el presupuesto

1. Entra como **Técnico**. En **Taller mecánico**, pulsa **Nuevo diagnóstico**.
2. Escribe la marca, el modelo y la patente. Describe los problemas que informó el cliente.
3. En **Reparaciones frecuentes**, busca por nombre o abre una categoría. Pulsa una reparación para agregarla. El sistema incorpora su tarifa fija y actualiza el total.
4. Si un trabajo queda fuera del catálogo, usa **Agregar trabajo manual** e indica su descripción y precio en pesos chilenos. Usa **Quitar reparación** para retirar una línea.
5. Revisa la lista y pulsa **Enviar a recepción**. La orden queda **En espera de autorización** hasta que el encargado registre la aceptación.

![Diagnóstico del Mazda 3 con pastillas delanteras por $65.000 y bujías por $45.000](docs/capturas/02-diagnostico.png)

## 3. Buscar la orden y registrar la aceptación

1. Entra como **Encargado**. En **Recepción y entregas**, pulsa **Presupuestos por aprobar**.
2. Para encontrar un vehículo, escribe en **Buscar** parte de la patente o del modelo y pulsa **Filtrar**. También puedes buscar por nombre una vez registrado el cliente. Usa **Estado**, **Presupuesto** o **Responsable** para acotar la lista. **Fecha más próxima** y **Fecha más lejana** ordenan por fecha prometida. Pulsa **Limpiar filtros** para volver a la vista inicial.
3. Pulsa **Registrar** en la fila del vehículo. Revisa los trabajos y el total con el cliente.

![Recepción muestra el presupuesto del vehículo DEMO21, filtrado por su patente](docs/capturas/03-busqueda-recepcion.png)

4. En **Registrar aceptación**, completa el nombre, el teléfono, la fecha prometida y el medio por el que el cliente aceptó.
5. Cuando el cliente acepte el presupuesto completo, marca la casilla de conformidad y pulsa **Autorizar y generar código**.
6. En **Seguimiento del cliente**, usa **Copiar código** y comparte el código con el cliente junto con la dirección de seguimiento de la instalación. En la demostración local, esa dirección es `http://localhost:5086/seguimiento` y se abre desde el equipo que ejecuta la app.

![Formulario de aceptación con los datos de ejemplo y el total del presupuesto confirmado](docs/capturas/04-aceptacion.png)

## 4. Actualizar cada reparación

1. Vuelve al perfil **Técnico**. En **Taller mecánico**, abre **Por iniciar** o **En reparación** y pulsa **Actualizar reparaciones** en la orden.
2. Pulsa **Iniciar** cuando comiences un trabajo. Su estado cambia de **Pendiente** a **En curso**.
3. Pulsa **Terminar** al completar ese trabajo. La orden actualiza la cuenta y el porcentaje de reparaciones terminadas.
4. Cuando todas las reparaciones estén terminadas, el vehículo aparecerá en **Listos para entregar** para el encargado.

![Orden autorizada con las pastillas terminadas y las bujías en curso, al 50 %](docs/capturas/05-reparaciones.png)

## 5. Consultar el avance como cliente

1. Desde el inicio, pulsa **Consultar mi reparación con un código**. También puedes usar la dirección de seguimiento que te comparta el taller.
2. Ingresa el código y pulsa **Consultar avance**. La pantalla muestra la fecha prometida, los trabajos y sus precios, el total aprobado y el porcentaje de reparaciones terminadas.
3. Pulsa **Actualizar avance** para consultar los cambios más recientes. La pantalla indica **Listo para retirar** cuando terminan todos los trabajos y **Vehículo entregado** después de que recepción confirme la entrega.

![Seguimiento desde un teléfono con una reparación terminada y otra en curso](docs/capturas/06-seguimiento.png)

## 6. Confirmar la entrega

1. En **Recepción y entregas**, pulsa **Listos para entregar** y luego **Entregar** en la fila correspondiente.
2. Cuando hayas entregado físicamente el vehículo al cliente, pulsa **Confirmar entrega** en la ficha.
3. Abre **Entregados** para verificar que la orden figure como **Entregada**.

![Recepción muestra la orden del Mazda con dos reparaciones completadas y estado Entregada](docs/capturas/07-entrega.png)

## Si algo no funciona

| Situación | Qué hacer |
|---|---|
| El formulario marca campos pendientes | Completa los campos señalados y vuelve a enviar. Si es un trabajo manual, ingresa un precio entero positivo. |
| El presupuesto aún está en espera | El encargado debe registrar la aceptación antes de que el técnico pueda iniciar los trabajos. |
| Sale un aviso al intentar guardar un cambio | Pulsa **Recargar orden**. Revisa el estado actualizado antes de volver a realizar la acción si aún corresponde. |
| Una orden desapareció de la lista | Usa **Limpiar filtros**. Para encontrar una orden cerrada, usa **Entregados** en recepción o el estado **Entregada**. |
| La página dice que no encontró el código | Comprueba que pegaste todo el código de seguimiento. Si persiste el aviso, consúltalo con el taller. |
| No encuentras la acción esperada | Verifica el perfil en la barra superior. Las acciones disponibles también dependen del estado de la orden. |

![Aviso de cambio en la orden y enlace Recargar orden](docs/capturas/08-conflicto.png)

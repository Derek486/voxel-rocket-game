# Giro aéreo por empuje diferencial

El controlador usa las cuatro toberas del modelo seleccionado como puntos de aplicación de fuerzas. `Rigidbody.AddForceAtPosition` produce simultáneamente empuje y el momento físico que corresponde a la distancia respecto del centro de masa. Se retiró el servo `AddTorque` que imponía una velocidad de giro sin depender de los motores.

## Controles actuales

| Control | Efecto |
| --- | --- |
| Espacio / W / ↑, o RT / botón inferior | Potencia colectiva de los motores |
| A/D o stick izquierdo | Repartir esa potencia entre los motores, solo en el aire |
| S / ↓ o LT | Reducir o cortar la potencia colectiva |
| R o Start | Reiniciar posición, combustible y estabilidad de lanzamiento |

Para girar, despega y mantén propulsión mientras usas A/D. Un lado aumenta la fuerza y el otro la disminuye. Al soltar la dirección, las potencias se igualan; el giro residual depende de la inercia y del Angular Damping. Puedes aplicar una orden contraria mientras propulsas para contrarrestar el giro.

S/LT ya no aplica una fuerza artificial opuesta a la velocidad. Para frenar la deriva debes orientar el cohete y usar el empuje en la dirección apropiada. Cortar motores deja actuar a la gravedad y a la amortiguación del Rigidbody.

## Tierra y aire

Un sondeo vertical de los colliders inferiores detecta apoyo o proximidad al suelo. Ignora los colliders de la propia nave, los triggers y las paredes verticales. El margen de suelo es 0.06 m.

Mientras haya apoyo/proximidad al suelo, A/D no crea desequilibrio entre motores. La nave despega con los motores equilibrados y permite la orden de giro cuando se separa de la plataforma. Sin potencia o sin combustible tampoco se crea giro comandado, aunque esté en el aire.

La estabilidad de lanzamiento conserva el eje inicial hasta la primera orden válida de giro aéreo con empuje. Dar una orden estando en tierra o sin potencia no libera ese eje. Después de maniobrar, la nave mantiene física lateral libre, incluso al soltar la dirección. R restablece el estado inicial.

Un aterrizaje inclinado puede hacer volcar o apoyar la nave por las fuerzas de contacto. El controlador no fuerza una corrección de ángulo al aterrizar.

## Gravedad e inercia

`Use Gravity` queda activado, `Is Kinematic` desactivado y la posición Y permanece libre en ambos modos de vuelo. La gravedad global del proyecto es `(0, -9.81, 0)` m/s². Se conserva el Damping editable en Rigidbody.

Una nave inclinada y sin motores cae. La gravedad uniforme no produce por sí sola un par que la enderece: puede conservar su inclinación durante la caída. Esta versión no impone una pose vertical después de una maniobra.

## Reparto de fuerza

Con potencia colectiva p y fuerza nominal F, cada motor aporta aproximadamente F·p/4 cuando no hay orden de giro. Con una orden d, los motores de un lado multiplican su fuerza por `(1 + d·delta)` y los del otro por `(1 - d·delta)`, usando su posición real sobre el eje local X para elegir el signo.

`Diferencia Empuje = 0.65` define delta. La suma de fuerzas se conserva; el giro no obtiene potencia ni combustible gratuitos. En el modelo actual los brazos laterales son aproximadamente ±0.21 m. Para F = 28 N, el momento máximo nominal de giro es aproximadamente 3.82 N·m. Las parejas delanteras/traseras reciben el mismo reparto y cancelan los momentos de cabeceo; se mantiene el plano XY del juego.

Las llamas voxel cambian de longitud con la potencia de cada motor. Son efectos visuales sin colliders ni masa. El Inspector de Nave muestra contacto, disponibilidad de giro y cuatro potencias relativas durante Play Mode.

## Escena, prefab y parámetros

Actualizados `Assets/Escenas/SampleScene.unity` y `Assets/CoheteVoxel/Flight/CoheteJugador.prefab`. La escena sitúa los pies cerca de la plataforma al comenzar, eliminando la separación de aproximadamente 0.4 m que tenía el punto de aparición anterior.

En `NaveController` puedes ajustar Diferencia Empuje, Distancia Suelo, Respuesta Dirección y Velocidad Angular Máxima. En Rigidbody puedes ajustar Linear/Angular Damping. El tope angular es una protección de simulación; el giro se genera con fuerzas en las toberas, no asignando rotaciones o velocidades angulares en cada paso.

Usa Assets > Refresh fuera de Play Mode. El menú Tools > Cohete Voxel > Aplicar giro aereo por motores vuelve a configurar gravedad, aparición y prefab. La comprobación de equilibrio incluye casos nuevos: dirección en suelo, dirección en el aire sin motor, caída por gravedad y giro con motores activos. El reporte nativo válido para esta revisión debe incluir `revision: vertical-balance-4-steering`.

Compilación y 20 pruebas del motor/reparto de empuje: PASS. Las referencias de escena/prefab, colisiones Convex y gravedad se comprobaron estáticamente. La simulación nativa actualizada se ejecuta con el editor al importar los cambios; no se afirma aprobada hasta que su nuevo reporte indique PASS. Los reportes están fuera del proyecto en `../CoheteVoxel/FlightPreview` y, para las pruebas nativas, en `Assets/CoheteVoxel/Flight/balance_report.json`.

## Corrección del bloqueo de A/D

Las sondas de suelo ahora se construyen desde la geometría local de los colliders y la posición/rotación física de Rigidbody. Dejan de depender de Collider.bounds, que podía reflejar una pose interpolada anterior. Al aceptar una orden de giro, también se comprueban las restricciones reales y se vuelve a configurar la inercia tras liberar Z.

El Inspector muestra Entrada A/D, Reparto de giro, Restricciones activas y Velocidad giro Z para distinguir entrada, detección de apoyo y respuesta física. Se mantiene la combinación Espacio + A/D en el aire.

Cinco regresiones sobre la función de sondeo comprueban despegue con pose visual atrasada, altura física, rotación y desplazamiento lateral. La prueba nativa añade un control explícito de potencia/foco y mide velocidad angular, posiciones de toberas, potencias y momento solicitado en caso de fallo.

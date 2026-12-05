# Overborne — Inertial Flight & Automatic Attitude Stabilization

Actualizar el sistema de navegación de la nave espacial de Overborne para incorporar movimiento espacial arcade con inercia, aceleración progresiva y autoestabilización lineal y angular.

Mantener la estética voxel pixel-art 3D, la jugabilidad lateral 2.5D y los sistemas existentes del videojuego.

## 1. Movimiento espacial

La nave debe desplazarse libremente sobre el plano XY mediante un sistema de propulsión progresiva.

- Permitir movimiento horizontal, vertical y diagonal.
- Normalizar el vector de entrada.
- Orientar progresivamente la proa hacia la dirección solicitada.
- Aplicar propulsión conforme la nave se alinea.
- Incrementar gradualmente la velocidad.
- Conservar temporalmente la inercia al cambiar de dirección.
- Evitar cambios instantáneos de posición, velocidad u orientación.
- Permitir rotaciones continuas de 360 grados.

La nave debe transmitir una sensación de masa, libertad e ingravidez.

## 2. Orientación y velocidad independientes

Separar completamente los siguientes conceptos:

- Dirección solicitada por el jugador.
- Orientación física de la nave.
- Vector de velocidad actual.
- Orientación objetivo.
- Orientación horizontal de reposo.
- Intensidad de propulsión.

La orientación de la nave no debe determinar directamente su velocidad.

Durante la desaceleración, la nave puede modificar su orientación mientras continúa desplazándose temporalmente en la dirección correspondiente a su inercia anterior.

No aplicar propulsión principal únicamente porque la nave esté rotando.

## 3. Autoestabilización al liberar los controles

Cuando el jugador deja de presionar cualquier dirección de movimiento, iniciar simultáneamente dos procesos independientes.

### Estabilización lineal

- Desactivar la propulsión principal.
- Conservar temporalmente la velocidad adquirida.
- Aplicar desaceleración progresiva.
- Reducir gradualmente el vector de velocidad hacia cero.
- Detener completamente el desplazamiento al alcanzar una tolerancia mínima.
- Evitar desplazamientos residuales o deriva permanente.

### Estabilización angular

- Abandonar la orientación de propulsión anterior.
- Establecer como orientación objetivo la posición horizontal natural de reposo.
- Rotar progresivamente hacia esa orientación.
- Utilizar el recorrido angular más corto.
- Aplicar una transición suave, preferiblemente con easing o amortiguación angular.
- Reducir gradualmente la velocidad angular conforme se aproxima a la orientación objetivo.
- Evitar giros bruscos, vibraciones y sobreoscilaciones.
- Finalizar con una orientación horizontal exacta.

Ambos procesos deben ejecutarse simultáneamente y no depender de que uno termine para iniciar el otro.

## 4. Orientación horizontal de reposo

Mantener una referencia a la última dirección horizontal válida solicitada por el jugador.

- Si la última dirección horizontal fue hacia la derecha, recuperar la orientación horizontal derecha.
- Si fue hacia la izquierda, recuperar la orientación horizontal izquierda.
- Si el movimiento es exclusivamente vertical, conservar la última referencia horizontal válida.
- Si la nave acaba de aparecer y no existe una dirección anterior, utilizar su orientación inicial configurada.

No invertir visualmente la parte superior e inferior del modelo cuando cambia la dirección horizontal. Resolver la orientación del modelo de manera coherente con la presentación 2.5D.

## 5. Ejemplos de comportamiento obligatorio

### Descenso

El jugador mantiene presionada la dirección hacia abajo.

La nave inclina progresivamente su proa hacia abajo y comienza a descender mientras incrementa su velocidad.

Cuando el jugador libera el control, la nave continúa descendiendo brevemente debido a la inercia.

Simultáneamente, comienza a recuperar su orientación horizontal.

Finalmente, deja de descender, termina de enderezarse y permanece flotando completamente estable.

### Ascenso

El jugador mantiene presionada la dirección hacia arriba.

La nave gira hacia arriba y acelera verticalmente.

Al liberar el control, desacelera mientras recupera progresivamente su orientación horizontal.

La corrección angular no debe producir aceleración horizontal accidental.

### Movimiento diagonal

La nave se orienta hacia la dirección diagonal solicitada y acelera.

Al liberar el control, conserva temporalmente su trayectoria diagonal mientras reduce su velocidad y recupera su orientación horizontal.

### Cambio de dirección durante la estabilización

Si el jugador vuelve a presionar una dirección antes de completar la estabilización, cancelar inmediatamente el proceso de autoalineación.

Establecer la nueva orientación objetivo y recuperar progresivamente la propulsión desde la velocidad y orientación actuales.

No reiniciar artificialmente el movimiento.

## 6. Impulso adicional

Implementar un modo Boost que aumente temporalmente la aceleración y velocidad máxima.

- Activar mediante Shift o la acción correspondiente del sistema de input existente.
- Requerir una dirección de movimiento válida.
- Incrementar progresivamente la intensidad de los motores.
- Incrementar los efectos visuales y sonoros.
- Aplicar consumo adicional de combustible cuando corresponda.
- Evitar cambios instantáneos de velocidad al activar o desactivar Boost.

Si el jugador libera las direcciones de movimiento durante Boost, desactivar el impulso e iniciar inmediatamente la estabilización lineal y angular.

## 7. Frenado activo

Implementar una acción de frenado independiente que reduzca la velocidad con mayor intensidad que la desaceleración automática.

Durante el frenado, recuperar también la orientación horizontal de reposo.

Evitar que el frenado genere velocidades inversas accidentales.

## 8. Estados de navegación

Definir estados claros para representar el comportamiento de la nave:

- Grounded: estacionada sobre una superficie.
- TakingOff: ejecutando el despegue.
- Steering: orientándose hacia una dirección solicitada.
- Thrusting: aplicando propulsión normal.
- Boosting: aplicando propulsión adicional.
- AutoStabilizing: desacelerando y recuperando orientación horizontal.
- Braking: aplicando frenado activo.
- Hovering: completamente estabilizada.
- Landing: ejecutando el aterrizaje.

La estabilización lineal y angular deben manejarse como procesos independientes, incluso cuando compartan un mismo estado general de navegación.

El estado Hovering únicamente debe alcanzarse cuando tanto la velocidad lineal como el error angular se encuentren dentro de sus respectivas tolerancias.

## 9. Animaciones y retroalimentación

Durante la estabilización:

- Reducir progresivamente las emisiones de los motores principales.
- Activar brevemente los propulsores secundarios de estabilización.
- Mostrar pequeñas partículas en las zonas correspondientes a la corrección angular.
- Reducir gradualmente el sonido del motor.
- Recuperar suavemente la distancia normal de la cámara.
- Transmitir visualmente una corrección automática de la posición de la nave.

Durante Hovering:

- Mantener la posición física completamente estática.
- Mantener la orientación horizontal.
- Mostrar una emisión energética mínima.
- Permitir una animación ambiental extremadamente sutil sobre el modelo visual, sin modificar la posición física ni los colliders.

No utilizar animaciones predefinidas que entren en conflicto con la orientación controlada por el sistema de navegación.

## 10. Implementación técnica

Respetar la arquitectura actual de Unity y los estándares establecidos en la documentación del proyecto.

- Utilizar un Rigidbody 3D restringido al plano XY.
- Procesar la simulación física mediante FixedUpdate.
- Separar la propulsión de la estabilización lineal y angular.
- Implementar una única autoridad sobre la posición, velocidad y rotación físicas.
- Desactivar la gravedad durante la navegación espacial.
- No permitir que la corrección angular genere desplazamientos accidentales.
- Exponer los parámetros de navegación mediante configuraciones reutilizables.
- Mantener compatibilidad con mejoras de motores, tiers, combustible y sistemas existentes.
- Desacoplar la representación visual de la simulación física.

## 11. Developer Playground

Actualizar el área de pruebas de navegación para validar:

- Ascenso y descenso con autoalineación.
- Movimiento diagonal.
- Desaceleración independiente de la rotación.
- Recuperación de orientación horizontal.
- Conservación de la última dirección horizontal.
- Interrupción de la estabilización mediante nuevos controles.
- Estabilización después de utilizar Boost.
- Frenado activo.
- Flotación completamente estática.
- Colisiones durante el proceso de estabilización.

Mostrar mediante herramientas de debugging:

- Vector de velocidad.
- Dirección solicitada.
- Orientación actual.
- Orientación objetivo.
- Orientación horizontal de reposo.
- Velocidad angular.
- Estado de navegación.
- Progreso de estabilización lineal y angular.

El resultado debe transmitir la sensación de una nave espacial con masa propia, propulsión progresiva e inercia, equipada con un sistema inteligente de estabilización que recupera automáticamente una posición horizontal y completamente estable cuando el jugador deja de controlarla.
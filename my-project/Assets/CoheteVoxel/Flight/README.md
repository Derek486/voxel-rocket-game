# Cohete jugable

El giro actual proviene de **empuje diferencial entre las cuatro toberas** y requiere estar en el aire con potencia. Consulta [VUELO_POR_PROPULSORES.md](VUELO_POR_PROPULSORES.md). S/LT ahora reduce o corta el empuje; ya no aplica frenado artificial.

Los conceptos **Mesh Collider Convex, Constraints y Damping** están implementados. Consulta [CONCEPTOS_FISICA.md](CONCEPTOS_FISICA.md) para ver la jerarquía, los valores y los pasos en el Inspector. Los colliders activos son ahora seis Mesh Colliders convexos; los Box Colliders se conservan desactivados como plantillas.

La escena **Assets/Escenas/SampleScene.unity** usa únicamente la variante **02 Actual**, gris clara y de sección cuadrada con esquinas recortadas. Las otras variantes están importadas como recursos, disponibles en Assets/CoheteVoxel/Variants.

El objeto de juego original **Nave** conserva su Rigidbody, NaveController, AudioSource y clip de motor. Su modelo antiguo queda inactivo como respaldo. **Visual_Cohete_Voxel** contiene el modelo elegido y **FlightColliders** sus seis colisiones simples. El prefab **Assets/CoheteVoxel/Flight/CoheteJugador.prefab** incluye los mismos componentes para reutilizarlo en otras escenas.

## Controles

| Acción | Teclado/ratón | Mando |
| --- | --- | --- |
| Empuje | Espacio, W o ↑ | RT o botón inferior (A/Cruz) |
| Inclinar izquierda/derecha | A/D o ←/→ | Stick izquierdo |
| Reducir/cortar el empuje | S o ↓ | LT |
| Reiniciar posición y combustible | R | Start/Menu |
| Acercar/alejar cámara | Rueda | Cruceta ↑/↓ |
| Restablecer cámara | C | Pulsar stick derecho |

El empuje y el giro aumentan gradualmente. Al soltar la dirección se igualan los motores; la inercia y el Angular Damping determinan el giro restante. Al cortar el empuje, la gravedad continúa actuando. El movimiento permanece en el plano XY del juego original, con límites de velocidad.

El combustible se consume con el empuje y se recupera al soltarlo. Al agotarlo debes soltar el acelerador y recuperar al menos un 10 % antes de volver a propulsar. El audio mantiene la introducción, el segmento de bucle 2–5.8 segundos y sus fundidos. Se ajusta suavemente con la potencia del motor.

La cámara sigue en LateUpdate con amortiguación, anticipación de velocidad, orientación estable y zoom limitado. El reinicio también recoloca la cámara. Los bindings son editables en **CoheteFlight.inputactions** y los parámetros siguen expuestos en los componentes de Nave/Main Camera.

## Actualización del editor

Los archivos de escena y prefab ya están guardados. Usa **Assets > Refresh** para que el editor detecte scripts/modelos; vuelve a cargar SampleScene si la tienes abierta con una versión anterior. El configurador de Editor comprueba la integración al importar `integrate.txt`. Menú manual: **Tools > Cohete Voxel > Integrar cohete jugable y controles**.

La copia previa a estos cambios se encuentra fuera de Assets, en **../CoheteVoxel/unity-integration-backup**, relativa a la raíz del proyecto Unity. Conserva también las modificaciones que ya tenías sin commit.

## Verificación

Se verificaron compilación contra Unity 6000.6.0f1, diez casos del motor/combustible y las referencias locales/GUID de la escena y prefab. Los reportes están en **../CoheteVoxel/FlightPreview**.

El lanzamiento de una segunda instancia de Unity para pruebas reales de física/entradas no pudo conectar con el servicio local de licencias. Por eso la ejecución en Play Mode queda pendiente de verificarse en el editor abierto. El menú **Tools > Cohete Voxel > Validar vuelo en Play Mode** ejecuta pruebas con eventos reales de teclado/mando, física, combustible, reinicio y cámara; guarda el resultado en `FlightValidation/playmode_report.json`. Ese comando entra y sale de Play Mode, sin cerrar el editor.

El render individual de **../CoheteVoxel/FlightPreview/cohete_jugador.png** se generó en Blender. No es una captura del editor Unity.

## Despegue y caída sin deriva lateral

La nave mantiene una trayectoria estrictamente vertical desde el inicio y después de R. Mientras no haya una orden intencional de giro, el Rigidbody solo permite traslación Y: X/Z y las tres rotaciones están bloqueadas. El empuje es vertical y se aplica en el centro de masa. Así las pequeñas correcciones del contacto con la plataforma no acumulan inclinación ni velocidad lateral.

Una orden A/D o de stick superior al umbral de 0.08 libera X y el giro Z únicamente cuando la nave está en el aire y hay empuje real. Soltar la dirección después de haber maniobrado NO devuelve automáticamente al centro de la plataforma. R sí restablece la posición inicial y el bloqueo vertical. El umbral adicional evita que un stick con ruido desbloquee la nave. Puedes desactivar `Mantener Trayectoria Vertical` si quieres física lateral libre desde el principio.

La geometría exterior tiene simetría exacta a nivel de voxels. Se corrigió el conducto trasero para que no reemplazara cuatro voxels de la raíz de una aleta. Aletas, toberas, motores y núcleos coinciden con sus pares reflejados. El contenedor visual se centra por sus dimensiones reales en Unity, sin depender del signo del eje de importación FBX. Los seis colliders están centrados en X/Z y su distribución produce un centro de masa local `(0, 0.80180617, 0)` con inercias diagonales aproximadamente `(1.46306123, 0.26946252, 1.46306123)` kg·m² para una masa de 1.5 kg.

El menú **Tools > Cohete Voxel > Verificar equilibrio y 60 despegues verticales** comprueba geometría, centra escena/prefab y simula 60 ciclos de vuelo con distintas duraciones de empuje en una escena física aislada. No entra en Play Mode ni simula la nave real del nivel. El reporte se guarda en `Assets/CoheteVoxel/Flight/balance_report.json`. La solicitud automática se ejecuta cuando el editor importa `balance_requested.txt` y está fuera de Play Mode. No se considera verificada esa simulación hasta que el reporte indique `PASS`.

Las pruebas matemáticas/geométricas y de compilación están en `../CoheteVoxel/FlightPreview`. La copia previa a este ajuste está en `../CoheteVoxel/vertical-flight-backup`.

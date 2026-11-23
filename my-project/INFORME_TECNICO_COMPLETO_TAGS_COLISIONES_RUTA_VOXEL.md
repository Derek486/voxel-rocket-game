# Informe técnico completo: uso de tags para detección de colisiones, obstáculos Blender y ruta voxel vertical

**Tema principal:** Uso de Tags para Detección de Colisiones de Objetos.  
**Proyecto:** `my-project` · **Revisión documental:** 2026-11-01, America/Lima.  
**Escena:** `Assets/Escenas/SampleScene.unity` · **Ruta:** `Ruta_Voxel_A_B`.  
**Modelos/ruta:** `blender-vertical-v1` · **Ajuste de giro:** `steering-responsive-v1`.  
**Evidencia vigente consultada:** validación Blender `PASS`; instalación Unity `PASS`; ruta, interacciones y giro `PASS`, **50 comprobaciones**.

Este documento consolida el desarrollo posterior al [informe del cohete voxel](INFORME_TECNICO_COMPLETO_COHETE_VOXEL.md): detección mediante tags y colliders, recargas, obstáculos, evolución del recorrido, generación de seis modelos en Blender, importación como prefabs y mejora de maniobrabilidad. Conserva el informe anterior como antecedente; no reproduce sus inventarios completos de las 33 piezas del cohete.

La revisión contrasta fuentes, manifiestos, prefabs, configuración y reportes guardados. **No vuelve a ejecutar las simulaciones ni modifica el juego.** No inspecciona modificaciones que pudieran permanecer sin guardar en la memoria del Editor. Los resultados históricos se identifican como tales y no se confunden con características actuales o pruebas exhaustivas de hardware.

## Índice

- [1. Resumen ejecutivo y estado comprobado](#resumen)
- [2. Objetivos, antecedentes y herramientas](#objetivos)
- [3. Conceptos principales: tags, colliders y Rigidbody](#conceptos)
- [4. Catálogo de tags y su uso real](#tags)
- [5. Identificación de la nave desde colliders hijos](#identificacion)
- [6. Colisiones sólidas frente a triggers](#eventos)
- [7. Arquitectura y estados del recorrido](#arquitectura)
- [8. Potenciadores de combustible y protección contra duplicados](#combustible)
- [9. Checkpoints ordenados y condición de victoria](#checkpoints)
- [10. Obstáculos, fallo, límites y reinicio](#reinicio)
- [11. HUD, guía visual y controles](#interfaz)
- [12. Evolución: recorrido horizontal a ascenso espacioso](#evolucion)
- [13. Ruta vertical definitiva y distribución de obstáculos](#ruta)
- [14. Seis modelos nuevos: fuentes y métricas](#modelos)
- [15. Generación voxel y construcción de colliders](#generacion)
- [16. Materiales y presentación en Blender](#materiales)
- [17. Exportación FBX y corrección de ejes](#ejes)
- [18. Importación, prefabs y migración segura](#integracion)
- [19. Ajuste del giro y fundamentos físicos conservados](#giro)
- [20. Errores encontrados, diagnósticos y soluciones](#errores)
- [21. Validación y resultados medidos](#pruebas)
- [22. Organización de archivos y herramientas de Editor](#archivos)
- [23. Reproducción y ampliación del trabajo](#reproduccion)
- [24. Respaldos, límites y conclusiones](#limites)
- [Anexo A. Las 50 comprobaciones de Unity](#anexo-pruebas)
- [Anexo B. Catálogo de scripts y funciones](#anexo-funciones)
- [Anexo C. Evidencias y revisión de fuentes](#anexo-evidencias)
- [Anexo D. Guía de diagnóstico por síntoma](#anexo-diagnostico)

---

<a id="resumen"></a>

## 1. Resumen ejecutivo y estado comprobado

Se amplió el prototipo de vuelo con un recorrido A → B que reconoce a la nave mediante su tag `Player`, procesa contactos físicos con obstáculos y utiliza triggers para checkpoints y combustible. El jugador conserva el control manual; no se implementó un piloto automático.

La primera versión, construida con primitivas Unity y desplazamiento predominantemente horizontal, permitió validar las interacciones. Después se generaron obstáculos reales en Blender, en un directorio superior al proyecto, se importaron como prefabs y se reorganizó el nivel como ascenso vertical de maniobras laterales suaves. Finalmente se ajustó el giro para reducir la sensación de pesadez.

| Área | Estado respaldado por archivos y reportes |
| --- | --- |
| Nave | Variante jugable `02_Actual`, conservada de la fase anterior |
| Identificación | `Player` en la raíz del Rigidbody; resolución mediante `attachedRigidbody` |
| Ruta | Cuatro balizas intermedias y una baliza final B, cinco puntos ordenados |
| Altura nominal de B | Y = 96 m; recorrido entre X = −2 y +3 m |
| Maniobra | Triggers de baliza de 14 m de ancho; recargas con volumen de 10 m de ancho |
| Recargas | Tres potenciadores; restauran hasta 100 unidades por intento |
| Obstáculos | Seis modelos distintos, doce instancias y 261 BoxColliders peligrosos |
| Fuentes | Seis `.blend`, seis `.fbx` y seis renders en `../ObstaculosVoxel/` |
| Materiales de obstáculos | Nueve materiales remapeados a URP/Lit |
| Colisión de la nave | Seis MeshColliders Convex activos bajo un Rigidbody principal |
| Validación Blender | Fuentes, reimportación FBX, dimensiones y partición de colisión: `PASS` |
| Validación de instalación | Seis modelos, doce instancias y 261 colliders: `PASS` |
| Validación Unity vigente | 50 comprobaciones: `PASS` |
| Ascenso continuo de prueba | Aproximadamente 6,77 s de simulación, con mando virtual y sin teletransportes |
| Giro comparado | 1,164 → 1,485 rad/s tras 0,65 s de empuje; mejora medida de aproximadamente 27,54 % |

**Las cifras se refieren a conceptos diferentes:** seis modelos no significan seis obstáculos en escena; doce instancias no significan doce colliders. Los 261 colliders pertenecen solo a los obstáculos peligrosos, no a toda la escena.

<a id="objetivos"></a>

## 2. Objetivos, antecedentes y herramientas

### 2.1. Objetivo general

Aplicar tags y eventos de física 3D para reconocer objetos y producir respuestas distintas ante contacto: registrar progreso, recuperar combustible, detectar impactos y completar un recorrido.

### 2.2. Objetivos específicos

1. Distinguir identificación semántica, detección física y reglas de juego.
2. Reconocer correctamente una nave con colliders compuestos.
3. Evitar recargas o avances repetidos por múltiples contactos.
4. Exigir checkpoints en orden y permitir reiniciar todos los elementos.
5. Modelar obstáculos voxel en Blender y conservar fuentes editables fuera de Unity.
6. Mantener huecos transitables mediante colliders ajustados a la ocupación real.
7. Adaptar el recorrido a la capacidad de ascenso y desplazamiento lateral del cohete.
8. Verificar las interacciones con física nativa, además de inspeccionar valores de configuración.

### 2.3. Base conservada y herramientas

El trabajo parte del cohete ya integrado: modelo voxel, propulsión por cuatro motores, combustible, audio, cámara, Input System, sondeo de suelo y restricciones del plano XY. No se reconstruyó la nave ni se sustituyó su control por movimiento directo del Transform.

| Herramienta | Uso |
| --- | --- |
| Unity 6000.6.0f1 | Escena, física 3D, prefabs, ejecución y validación |
| URP 17.6.0 | Materiales Lit de obstáculos y recursos del juego |
| Input System 1.20.0 | Acciones de vuelo/cámara y mando virtual de pruebas |
| Blender 5.2.2 LTS | Generación de mallas, fuentes `.blend`, exportación FBX y renders |
| Python y `bpy` | Generación procedural, manifiesto y validación de modelos |
| C# / UnityEditor | Comportamientos, importadores, migración, Inspector y pruebas |

Las versiones de paquetes proceden del proyecto; la versión del Editor consta en `ProjectSettings/ProjectVersion.txt`. No se utilizaron modelos descargados ni generación de imágenes por IA para construir estos obstáculos. Los renders son salidas de Blender, no capturas de Unity.

<a id="conceptos"></a>

## 3. Conceptos principales: tags, colliders y Rigidbody

| Concepto | Definición aplicada al proyecto |
| --- | --- |
| Tag | Etiqueta que clasifica un GameObject, por ejemplo `Player` o `FuelPickup` |
| `CompareTag` | Comprobación explícita de una etiqueta previamente definida en Unity |
| Collider | Volumen invisible que participa en contactos y consultas físicas |
| Trigger | Collider que detecta superposición sin resolver un contacto sólido |
| Rigidbody | Componente que representa el cuerpo físico; la nave posee uno en su raíz |
| Collider compuesto | Varios colliders hijos asociados al mismo Rigidbody |
| Layer / LayerMask | Clasificación empleada para filtrar interacción física y consultas |
| Prefab | Asset reutilizable que conserva jerarquía, componentes y referencias |
| Estado de juego | Condición lógica que decide si un contacto todavía puede producir un efecto |
| Idempotencia | Un contacto repetido no vuelve a aplicar una acción que ya fue consumida |
| Callback | Método invocado por Unity ante un evento, como `OnTriggerEnter` |
| Bounds | Caja de límites usada para detectar que la posición física sale de la zona permitida |

### Separación fundamental

```text
Collider/Rigidbody → detectan el contacto.
Tag Player         → identifica al participante admitido.
Componente C#      → define qué clase de interacción corresponde.
Estado/referencias → deciden si puede ejecutarse y con qué resultado.
```

**Un tag no crea colisiones, no añade un collider y no ejecuta código por sí mismo.** Tampoco reemplaza la matriz de colisiones por capas. Un objeto puede tener el tag correcto y no generar el evento esperado si carece de collider, las capas no interactúan o su configuración física es incompatible.

Cada GameObject tiene un solo tag. Las etiquetas **no se heredan automáticamente entre padres e hijos**. Esto resulta decisivo en la nave: el collider que toca un depósito puede estar en un hijo `Untagged`, aunque su cuerpo principal sea `Player`.

Las APIs utilizadas son de física **3D**: `Collider`, `Collision`, `BoxCollider`, `MeshCollider` y `Rigidbody`. No se mezclaron con `Collider2D`, `Rigidbody2D` ni callbacks terminados en `2D`.

<a id="tags"></a>

## 4. Catálogo de tags y su uso real

`RocketRouteTags.cs` centraliza los nombres para evitar cadenas inconsistentes entre scripts. El instalador registra los tags personalizados sin duplicarlos en `ProjectSettings/TagManager.asset`.

| Tag exacto | Tipo | Asignación | Papel en la implementación |
| --- | --- | --- | --- |
| `Player` | Integrado en Unity | GameObject raíz `Nave`, con Rigidbody | Filtro de identidad mediante `body.CompareTag(Player)` |
| `RouteCheckpoint` | Personalizado | Raíz de balizas 1–4, con trigger | Clasificación de balizas; el componente procesa el avance |
| `FuelPickup` | Personalizado | Raíz de cada depósito, con trigger | Clasificación de recargas; también verificada en la validación |
| `Obstacle` | Personalizado | Raíz del obstáculo y cada hijo con BoxCollider peligroso | Clasificación, auditoría y filtrado de consultas de despeje |
| `LaunchPad` | Personalizado | Plataforma inicial | Identifica la zona de despegue; no sustituye el sondeo de suelo |
| `Finish` | Integrado en Unity | Baliza final B y raíz del muelle lateral B | Clasificación de llegada; no concede victoria por sí solo |

`Player` y `Finish` no necesitan figurar en la lista de tags personalizados porque Unity ya los incluye. Los nombres distinguen mayúsculas y minúsculas; cambiar una etiqueta exige revisar las referencias correspondientes.

### Qué se verifica realmente durante el juego

- El filtro compartido de participantes **sí compara `Player` en ejecución**.
- Los scripts de checkpoint y combustible no realizan un `switch` sobre todos los tags: su tipo de componente ya determina la interacción y luego consultan a `RocketRoute`.
- Un collider peligroso utiliza `RocketRouteObstacle`. Cambiar únicamente su tag no elimina ese componente ni su reacción al impacto; sí rompe su clasificación y puede invalidar la comprobación de corredor.
- El sondeo de apoyo de `NaveController` filtra geometría, capas, cuerpo y normales; **no exige el tag `LaunchPad`**.
- La victoria exige que el objeto sea exactamente el siguiente checkpoint configurado. El muelle lateral puede tener `Finish` en su raíz y seguir siendo una superficie segura, sin activar victoria.

Esta distinción evita atribuir a las etiquetas decisiones que pertenecen al código. El diseño combina **clasificación por tag**, **comportamientos por componente** y **autorización por estado/referencia**.

<a id="identificacion"></a>

## 5. Identificación de la nave desde colliders hijos

La función de producción que comparten checkpoints, recargas y obstáculos es:

```csharp
public static NaveController FindShip(Collider other)
{
    if (other == null || other.attachedRigidbody == null) return null;
    var body = other.attachedRigidbody;
    return body.CompareTag(Player) ? body.GetComponent<NaveController>() : null;
}
```

### Recorrido de una detección

1. Unity entrega el collider que participó en el contacto.
2. `attachedRigidbody` identifica el cuerpo físico al que pertenece.
3. Se comprueba `Player` en ese cuerpo, no en la pieza visual o collider hijo.
4. Se obtiene `NaveController` del mismo GameObject del Rigidbody.
5. `RocketRoute` comprueba además que sea la nave asignada a ese recorrido.

```text
Nave [Player]
├── Rigidbody + NaveController
└── FlightColliders
    ├── Convex_Casco [Untagged] ── contacto ──┐
    ├── Convex_Nariz [Untagged]               ├─ attachedRigidbody → Nave → CompareTag
    └── otros cuatro hulls                   ┘
```

Así se evita exigir el tag `Player` en cada hijo. También se rechazan colliders estáticos sin Rigidbody, cuerpos de otro tipo y cuerpos etiquetados como jugador pero sin el controlador esperado.

**Configuración requerida:** `Player`, Rigidbody y `NaveController` deben coincidir en la raíz física de la nave. La función no busca indiscriminadamente cualquier controlador en toda la escena ni identifica al jugador por su nombre.

<a id="eventos"></a>

## 6. Colisiones sólidas frente a triggers

| Interacción | Collider del elemento | Callback | Consecuencia |
| --- | --- | --- | --- |
| Tocar un obstáculo | BoxCollider sólido, `Is Trigger=false` | `OnCollisionEnter(Collision)` | Contacto físico y fallo del intento |
| Entrar en una baliza | BoxCollider, `Is Trigger=true` | `OnTriggerEnter(Collider)` | Intento de registrar el checkpoint |
| Permanecer en una baliza | El mismo trigger | `OnTriggerStay(Collider)` | Nueva oportunidad si ahora corresponde por orden |
| Tocar o permanecer en una recarga | BoxCollider trigger | `OnTriggerEnter` / `OnTriggerStay` | Restauración de combustible si procede |
| Salir del área permitida | Bounds lógico, no collider | Comprobación en `Update` | Fallo por posición fuera de límites |

Los obstáculos son estáticos: no se añadió un Rigidbody a cada caja. La nave aporta el cuerpo dinámico y sus colliders Convex. Esta configuración permite los eventos físicos utilizados sin convertir cada voxel en un objeto dinámico independiente.

Los triggers detectan, pero no bloquean el paso. Sus modelos visuales no necesitan colliders sólidos adicionales. Los marcos de baliza, rótulos y cubos de guía son decorativos; añadirles colliders sólidos accidentalmente cambiaría la jugabilidad.

`OnTriggerStay` tiene dos usos concretos:

- Una baliza que aún no correspondía puede activarse si el jugador sigue dentro cuando avanza el punto anterior.
- Una recarga que no se consumió por depósito lleno puede aplicarse después de que el motor gaste combustible, sin obligar a salir y volver a entrar.

No se implementó una acción de salida mediante `OnTriggerExit`, porque progreso y recargas se consideran eventos consumibles, no efectos que deban mantenerse exclusivamente mientras dura una superposición.

<a id="arquitectura"></a>

## 7. Arquitectura y estados del recorrido

| Clase | Responsabilidad |
| --- | --- |
| `RocketRouteTags` | Nombres de etiquetas y resolución de la nave física |
| `RocketRoute` | Estado global, orden de puntos, límites, fallo, victoria, reinicio y HUD |
| `RocketRouteCheckpoint` | Detección de entrada/permanencia y estado visual de una baliza |
| `RocketFuelPickup` | Recarga única, rotación del modelo y reactivación al reiniciar |
| `RocketRouteObstacle` | Notificación de contactos sólidos con la nave |
| `NaveController` | Movimiento existente más APIs para restaurar combustible y detener vuelo |

### Estados de `RocketRoute`

| Estado | Interacciones admitidas | Salida |
| --- | --- | --- |
| `Flying` | Progreso y combustible para la nave asignada | Choque/límites → `Crashed`; último punto → `Completed` |
| `Crashed` | Se ignoran nuevas recargas, impactos y checkpoints | Reinicio automático tras 1,5 s o R |
| `Completed` | Se conserva el resultado y no se admite nuevo progreso | R inicia otro intento |

`Flying` significa intento activo; no prueba por sí solo que la nave esté separada del suelo. El apoyo físico se controla por `NaveController.EnSuelo`.

```mermaid
flowchart TD
    A[Collider entra o colisiona] --> B[attachedRigidbody]
    B --> C{Tag Player y NaveController}
    C -->|No| X[Ignorar]
    C -->|Sí| D{Nave asignada e intento activo}
    D -->|No| X
    D -->|Sí| E{Componente que recibió el evento}
    E --> F[Checkpoint: validar siguiente punto]
    E --> G[Recarga: restaurar cantidad y consumir una vez]
    E --> H[Obstáculo: registrar fallo y detener vuelo]
```

El evento `NaveController.Reiniciada` coordina la restauración del nivel. `RocketRoute` se suscribe en `OnEnable` y se desuscribe en `OnDisable`. Al reiniciar se limpian índice, contador, balizas alcanzadas y recargas consumidas. La cámara mantiene su suscripción previa para recolocarse.

<a id="combustible"></a>

## 8. Potenciadores de combustible y protección contra duplicados

### 8.1. Condiciones de recogida

`RocketFuelPickup.TryCollect` exige que el depósito no haya sido recogido, exista una ruta, el participante sea la nave admitida y el intento siga en `Flying`. Después llama a `NaveController.RestaurarCombustible(cantidad)`.

La API rechaza cantidades negativas, cero, NaN e infinito; limita el resultado a la capacidad y devuelve **la cantidad realmente restaurada**, no la cantidad solicitada.

```text
combustible_nuevo = Clamp(combustible_anterior + cantidad, 0, capacidad)
restaurado       = combustible_nuevo − combustible_anterior
```

Si queda combustible positivo, elimina el estado de motor agotado. Así una recarga puede devolver potencia aunque previamente se hubiera vaciado el depósito.

### 8.2. Una sola recarga por intento

Si `restaurado <= 0`, el objeto permanece disponible. Si es positivo:

1. Se establece `Recogido=true` antes de desactivar el objeto.
2. Se notifica a la ruta y aumenta el contador una sola vez.
3. Se desactiva el GameObject con `SetActive(false)`.

Una nave con seis hulls puede generar más de un callback sobre el mismo trigger. La bandera impide multiplicar el premio. No se destruye el depósito: `ResetPickup` limpia su bandera, restablece la rotación visual y lo reactiva para el siguiente intento.

Con 90 unidades en una capacidad de 100, una recarga configurada en 100 restaura 10 y se consume. Con 100 unidades no se consume; si la nave permanece dentro y después gasta combustible, `OnTriggerStay` puede recogerla.

### 8.3. Parámetros y diferencia escena/prefab

| Parámetro | Instancia de la ruta | Prefab jugable |
| --- | ---: | ---: |
| Capacidad máxima | 100 | 100 |
| Consumo a potencia completa | 15 unidades/s | 15 unidades/s |
| Regeneración pasiva | **0 unidades/s** | **5 unidades/s** |
| Cantidad por potenciador | Hasta 100 | No pertenece al controlador del prefab |
| Respuesta de motor | 0,18 s | 0,18 s |

La regeneración se desactivó **solo en la instancia de esta escena**, para que los potenciadores tengan una función. Esto no equivale a eliminar esa mecánica del prefab ni a cambiar el consumo.

El trigger de recogida mide 10 × 4 × 6 m en X/Y/Z, mientras el modelo de depósito es más pequeño. La amplitud es deliberada para un cohete de corrección lateral lenta. Solo rota el hijo visual a 55°/s; el volumen de detección permanece estable.

<a id="checkpoints"></a>

## 9. Checkpoints ordenados y condición de victoria

`RocketRouteCheckpoint` identifica a la nave y delega en `RocketRoute.TryReach`. La ruta acepta únicamente:

```text
nave recibida == nave configurada
estado == Flying
checkpoint recibido == SiguientePunto
```

El orden depende del array `puntos`, no del nombre, color o posición de un objeto. Cambiar `Baliza_2` por otro nombre no altera automáticamente su índice.

Cuando un punto válido se alcanza, se marca `Alcanzado=true`, se incrementa `SiguienteIndice` y se actualiza el aviso. Las balizas intermedias cambian de cian a verde mediante `sharedMaterial`; B ya utiliza la paleta verde de llegada. La bandera evita avances repetidos por los distintos colliders de la nave.

Al registrar el quinto punto se establece `Completed` y se llama a `DetenerVuelo`. Entrar primero a B no termina la partida. Tampoco termina por tocar cualquier objeto `Finish` ni por aterrizar en el muelle.

**Alcance de la regla:** se comprueba secuencia de superposiciones, no que el centro del cohete atraviese el plano central en dirección ascendente. Basta que un hull válido interseque el trigger del punto esperado. No se exige salir del volumen anterior, mantener velocidad Y positiva ni reproducir exactamente la línea de cubos cian.

Los checkpoints registran progreso, **no posiciones de reaparición**: un choque devuelve a A, no a la última baliza.

<a id="reinicio"></a>

## 10. Obstáculos, fallo, límites y reinicio

En cada hijo peligroso con BoxCollider se añade `RocketRouteObstacle`. Su evento central es:

```csharp
void OnCollisionEnter(Collision collision)
{
    var ship = RocketRouteTags.FindShip(collision.collider);
    if (ship != null && ruta != null)
        ruta.Crash(ship, "Impacto con " +
            (transform.parent != null ? transform.parent.name : name));
}
```

El nombre se usa solo para el mensaje. La detección de jugador no depende de que el objeto se llame `Nave`. El fallback evita una referencia nula si el script se coloca en un objeto sin padre.

`Crash` valida nave y estado, registra el motivo, programa el reinicio a `Time.time + 1.5f` y detiene el vuelo. Los contactos adicionales del mismo impacto se ignoran al dejar de estar en `Flying`.

`DetenerVuelo` limpia entrada, fuerzas visuales y audio, pone velocidades a cero y vuelve cinemático el Rigidbody. No deshabilita `NaveController` ni pausa globalmente el tiempo: **R sigue disponible**.

`Reiniciar` restaura cuerpo dinámico y gravedad, pose inicial, velocidades cero, combustible completo, motor habilitado y restricciones verticales. Emite `Reiniciada`; la ruta repone todas las recargas y elimina el progreso anterior.

También se produce fallo al salir la **posición del Rigidbody** del Bounds permitido. No se requiere un collider gigante alrededor del nivel. La comprobación no usa la envolvente completa del cohete: una aleta puede sobresalir parcialmente mientras la raíz siga dentro.

La demora depende de `Time.time`: con el juego pausado no avanza el contador. No se implementaron puntos de vida, daño proporcional a velocidad, explosiones ni umbrales de impacto; cualquier contacto admitido con estos obstáculos falla el intento.

<a id="interfaz"></a>

## 11. HUD, guía visual y controles

La ruta añade una ayuda básica con `OnGUI`: porcentaje de combustible, balizas registradas, siguiente destino, recargas y mensajes de progreso/fallo/victoria. Ajusta la escala según el ancho de pantalla y restaura la matriz GUI al terminar. No es un sistema nuevo de Canvas, UI Toolkit ni menús de producción.

Los cubos cian de guía, de aproximadamente 0,22 m, se colocan entre puntos con separación nominal de 1,8 m y desplazamiento Z de +2,7 m. Son decoración sin colliders. Los Gizmos dibujan la línea del recorrido y los límites al seleccionar la raíz.

| Acción | Control principal | Regla |
| --- | --- | --- |
| Propulsar | Espacio; también W/↑ o RT | Consume combustible según potencia real |
| Girar | A/D; flechas o stick izquierdo | Requiere aire y motor encendido |
| Recortar potencia | S/↓ o LT | No añade una fuerza gratuita de frenado |
| Reiniciar intento | R o Start/Menu | Devuelve a A y repone el nivel |
| Zoom | Rueda o cruceta del mando | Conserva el seguimiento existente |
| Restablecer cámara | C o pulsar stick derecho | Recentra y restablece distancia |

La cámara, audio y llamas voxel proceden de la fase anterior y se conservaron. El informe previo indicaba que no existía un HUD nuevo; **esa afirmación describe aquella revisión**, no esta ampliación con `RocketRoute.OnGUI`.

<a id="evolucion"></a>

## 12. Evolución: recorrido horizontal a ascenso espacioso

| Fase | Decisión implementada | Motivo de evolución |
| --- | --- | --- |
| Prototipo inicial | Primitivas Unity, cinco balizas, tres depósitos y once obstáculos con 43 colliders | Validar tags, contactos, orden, recarga y reinicio |
| Primeros ajustes | Corrección de pórticos que invadían la meta o el corredor | Un marco visible no garantizaba paso físico libre |
| Cambio solicitado | Obstáculos creados en Blender, fuera de `my-project` | Conservar modelos editables y usar prefabs importados reales |
| Rediseño espacial | Ascenso dominante, balizas amplias y cambios laterales cortos | El desplazamiento lateral del cohete resultaba lento para el recorrido horizontal |
| Perfil final | Seis modelos, doce obstáculos, 261 colliders, B a Y=96 m | Mayor espacio de maniobra y variedad sin exigir grandes cruces horizontales |
| Ajuste posterior | Mayor respuesta y límite de giro | Reducir sensación de pesadez sin aumentar empuje o velocidad lineal |

### Coordenadas históricas frente a actuales

| Punto | Prototipo horizontal X/Y | Ruta vertical X/Y |
| --- | --- | --- |
| 1 | (0, 9) | (0, 12) |
| 2 | (10, 16) | (3, 30) |
| 3 | (23, 21) | (−2, 50) |
| 4 | (36, 17) | (3, 72) |
| B | (48, 9) | (0, 96) |

El prototipo exigía avances laterales de hasta 13 m entre puntos y terminaba descendiendo. La ruta actual avanza verticalmente entre 18 y 24 m después de la primera baliza, con cambios X de solo 3 o 5 m.

La implementación base permanece en `RocketRouteSetup.InstallBase` como bootstrap. Si existe el manifiesto Blender, el instalador principal delega a la migración vertical. Los prefabs de primitivas se conservaron como assets anteriores, no como los doce obstáculos finales.

<a id="ruta"></a>

## 13. Ruta vertical definitiva y distribución de obstáculos

### 13.1. Puntos y volúmenes

| Elemento | Posición X/Y/Z nominal | Configuración |
| --- | --- | --- |
| A | X/Z iniciales conservados; Y de aparición ≈1,612 m en la escena base | Plataforma inicial existente |
| Baliza 1 | (0, 12, 0) | Trigger 14 × 7 × 7 m |
| Baliza 2 | (3, 30, 0) | Trigger amplio + recarga 1 |
| Baliza 3 | (−2, 50, 0) | Trigger amplio + recarga 2 |
| Baliza 4 | (3, 72, 0) | Trigger amplio + recarga 3 |
| B | (0, 96, 0) | Último trigger; no exige aterrizar |
| Muelle lateral B | (16, 91, 0) | Superficie segura apartada del ascenso |

El instalador toma Z de la nave; los valores anteriores corresponden al plano Z=0 de la escena. El muelle se desplazó al costado para no colocar una plataforma sólida debajo de la meta y bloquear una llegada desde abajo.

Límites: centro `(0,54,0)`, tamaño `(64,132,16)` m, equivalentes a X∈[−32,32], Y∈[−12,120], Z∈[−8,8]. La nave sigue restringida a vuelo XY.

### 13.2. Obstáculos colocados

| Instancia | Modelo | X/Y | Cajas |
| --- | --- | --- | ---: |
| Roca_Inicio_Izquierda | Roca_Estratificada | (−15, 10) | 7 |
| Roca_Inicio_Derecha | Roca_Estratificada | (15, 19) | 7 |
| Columna_01 | Columna_Fragmentada | (−16, 30) | 6 |
| Asteroide_01 | Asteroide_Mineral | (16, 39) | 73 |
| Portal_Ascenso_01 | Portal_Ascenso | (0, 43) | 15 |
| Cristales_01 | Cristales_Voxel | (−16, 52) | 10 |
| Chatarra_01 | Satelite_Chatarra | (17, 61) | 19 |
| Roca_Central | Roca_Estratificada | (−16, 69) | 7 |
| Portal_Ascenso_02 | Portal_Ascenso | (0, 79) | 15 |
| Asteroide_02 | Asteroide_Mineral | (17, 86) | 73 |
| Cristales_02 | Cristales_Voxel | (−15, 93) | 10 |
| Chatarra_Final | Satelite_Chatarra | (18, 102) | 19 |
| **Total** | **6 modelos / 12 instancias** | | **261** |

Los portales forman marcos en el plano XZ, atravesables al subir por Y. Su abertura central es de **20 m en X × 6 m en Z**, no un hueco de 20 × 6 m en la vista XY.

La geometría y los triggers amplios permiten completar el ascenso prácticamente recto en X=0. Los desplazamientos laterales son opcionales; no se impuso un zigzag obligatorio que contradijera el objetivo de facilitar maniobras.

<a id="modelos"></a>

## 14. Seis modelos nuevos: fuentes y métricas

Fuentes editables: `../ObstaculosVoxel/Models/`. Cada nombre de la tabla dispone de `.blend` y `.fbx`; existen además `.blend1` de respaldo y un render en `../ObstaculosVoxel/renders/`.

| Modelo | Rasgos | Tamaño X/Y/Z (m) | Voxels | Vértices de fuente | Triángulos | Cajas por prefab |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| Roca_Estratificada | Terrazas, saliente y veta mineral | 8,5 / 6 / 6 | 1.492 | 3.712 | 1.856 | 7 |
| Asteroide_Mineral | Volumen irregular, corte y variación de mineral | 7,5 / 7 / 6 | 1.194 | 3.376 | 1.688 | 73 |
| Columna_Fragmentada | Base, estratos, capitel y señal naranja | 6 / 9 / 5 | 1.124 | 3.360 | 1.680 | 6 |
| Portal_Ascenso | Marco abierto y bandas de advertencia | 28 / 3 / 11 | 3.424 | 11.072 | 5.536 | 15 |
| Satelite_Chatarra | Cuerpo, soportes, paneles segmentados y antena | 9 / 5 / 3,5 | 342 | 2.080 | 1.040 | 19 |
| Cristales_Voxel | Tres columnas escalonadas sobre roca | 7 / 8,5 / 5 | 597 | 3.320 | 1.660 | 10 |
| **Una copia de cada modelo** | | | **8.173** | **26.920** | **13.460** | **130** |

Con las repeticiones del nivel, los obstáculos suman **27.096 triángulos equivalentes** y 261 cajas. No se incluyen cohete, depósitos, plataformas, marcos, rótulos ni efectos en ese conteo geométrico.

Las métricas proceden del manifiesto final y su validación, no de estimar las imágenes. Cada modelo nuevo se guarda como una malla visual; no se confunde con las 33 mallas independientes del cohete. Las separaciones de vértices por cara son deliberadas para sombreado plano; no se afirma una topología soldada apta para impresión 3D.

![Asteroide mineral voxel generado en Blender](../ObstaculosVoxel/renders/Asteroide_Mineral.png)

*Render de presentación de Blender. La forma escalonada y sus materiales proceden del generador, no de un conjunto sustituto de cubos Unity.*

![Portal de ascenso generado en Blender](../ObstaculosVoxel/renders/Portal_Ascenso.png)

*El marco se atraviesa verticalmente por su abertura. Esta imagen no prueba una colisión: el despeje se verifica mediante cajas y pruebas físicas.*

<a id="generacion"></a>

## 15. Generación voxel y construcción de colliders

### 15.1. Ocupación y mallado

`generate_obstacles.py` utiliza un diccionario `cells[(x,y,z)] = material`. Cada celda corresponde a **0,5 m**. Las formas se componen de bloques, estratos y perfiles discretos; el asteroide emplea una condición elipsoidal perturbada y una retirada de celdas para su corte irregular.

Para cada voxel se consultan los seis vecinos. Si otro voxel ocupa el lado contiguo, no se genera esa cara interna. Las caras expuestas se convierten en quads con un material y sombreado plano.

**Diferencia respecto al generador del cohete:** aquí el mallado visual elimina caras internas, pero no fusiona todos los quads coplanares ni suelda sus vértices. El algoritmo greedy de esta ampliación se aplica principalmente a la **partición volumétrica de colliders**. No deben trasladarse al obstáculo las métricas u optimizaciones documentadas para la malla del cohete.

### 15.2. Corrección de piezas delgadas

Redondear de manera independiente ambos extremos de una caja podía eliminar detalles de una sola celda por el redondeo al par de Python. Por ejemplo, los límites ±0,25 m, divididos entre 0,5, producían ±0,5; ambos podían redondearse a cero.

La versión final calcula primero el número de celdas y después el origen:

```python
counts = [max(1, round(length / CELL)) for length in size]
lo = [math.floor(center[i] / CELL - counts[i] / 2 + 0.5)
      for i in range(3)]
hi = [lo[i] + counts[i] for i in range(3)]
```

Esto conserva el espesor mínimo. El centrado se ajusta a la cuadrícula; no se promete preservar exactamente cualquier coordenada continua previa a esa cuantización.

### 15.3. Partición greedy de cajas

`merged_colliders` toma una celda pendiente, extiende el bloque en X, después en Z y finalmente en Y mientras todas las celdas requeridas estén ocupadas. Retira las celdas cubiertas y repite hasta agotar el conjunto.

El resultado es una partición de cajas sólidas sin solapamientos interiores. Puede unir celdas de materiales diferentes porque el color no cambia la ocupación física. No genera una caja por voxel ni una única envolvente que rellene todos los huecos.

```text
Volumen de voxels = número_de_voxels × (0,5 m)³
Volumen de cajas  = Σ (ancho × alto × profundidad)
```

El generador comprueba que cubrió todas las celdas. El validador contrasta el volumen total y comprueba que las cajas no se intersequen interiormente. La partición procede de la misma ocupación que genera la malla; no se afirma que sea el número mínimo global posible de cajas.

En particular, el portal conserva su hueco: una caja única de 28 × 3 × 11 m impediría el ascenso y no representaría el modelo real.

<a id="materiales"></a>

## 16. Materiales y presentación en Blender

| Material | RGB normalizado | Uso visual |
| --- | --- | --- |
| VX_Ob_Basalt | (0,16; 0,22; 0,29) | Bases oscuras |
| VX_Ob_Stone | (0,32; 0,42; 0,48) | Roca y estructuras |
| VX_Ob_Dust | (0,55; 0,63; 0,65) | Estratos claros |
| VX_Ob_Ore | (0,12; 0,73; 0,80) | Mineral cian y detalles luminosos |
| VX_Ob_Metal | (0,10; 0,15; 0,21) | Metal oscuro |
| VX_Ob_Orange | (1,00; 0,31; 0,06) | Advertencias |
| VX_Ob_Ivory | (0,83; 0,87; 0,79) | Cuerpo y paneles claros |
| VX_Ob_Crystal | (0,55; 0,28; 0,86) | Cristales violetas |
| VX_Ob_Solar | (0,08; 0,30; 0,51) | Paneles del satélite |

Son materiales de color por cara, **no los atlas pixelados del cohete**. En Blender se usa Principled BSDF, roughness 0,85 y emisión suave de mineral/cristal. En Unity se remapean a URP/Lit, smoothness 0,12 y emisión escalada a 0,25 para esos dos materiales. Los parámetros de ambas aplicaciones no se presentan como equivalencia fotométrica exacta.

Cada `.blend` incluye una cámara ortográfica, mundo y tres luces de área: principal, relleno y contraluz. Los renders utilizan Cycles, 24 muestras, transformación AgX y resolución 960 × 720. Cámaras y luces no se exportan dentro del FBX de juego.

Los depósitos y marcos siguen usando sus materiales básicos anteriores. Cambiar un material o el color del objeto no cambia su tag, collider o comportamiento.

<a id="ejes"></a>

## 17. Exportación FBX y corrección de ejes

El exportador selecciona solo la malla y utiliza forward −Z, up Y, unidades aplicadas, normales de cara y animación desactivada. Se conserva el `.blend` editable fuera de `Assets`; Unity recibe copias FBX y el manifiesto.

### Conversión comprobada para esta cadena

```text
Coordenadas de diseño: (x, y, z)
Blender:               (x, −z, y)
Unity importado:       (−X_Blender, Z_Blender, −Y_Blender)
Resultado Unity:       (−x, y, z)
```

El generador aplica el cambio de signo a X en los **centros de las cajas y de la envolvente del manifiesto**. Los tamaños siguen siendo positivos. Esto alinea los datos físicos con el FBX importado sin escalas negativas ni rotaciones compensatorias adicionales.

La primera comprobación detectó una roca con centro X importado −0,25 frente a +0,25 esperado. Se ensayó una rotación de 180° en Y del visual: corregía X, pero también invertía Z, y el portal pasaba de centro Z=−0,5 a +0,5. **Esa solución intermedia se descartó**. La corrección final se realizó en la convención del manifiesto.

El importador compara centro y tamaño reales con los datos esperados y rechaza desalineaciones mayores que la tolerancia de 0,03 m de sus comparaciones vectoriales. La validación de ida y vuelta en Blender usa tolerancia de 0,001 m por componente de dimensión/centro. Son verificaciones distintas y no deben confundirse.

Esta correspondencia describe el exportador/importador usado aquí; no es una regla universal para cualquier FBX, aplicación o configuración de ejes.

<a id="integracion"></a>

## 18. Importación, prefabs y migración segura

### 18.1. Prefab de obstáculo

```text
Asteroide_Mineral [Obstacle]
├── Visual_Blender
│   └── instancia FBX              Malla y materiales importados
├── Collider_000 [Obstacle]
│   ├── BoxCollider               Is Trigger=false
│   └── RocketRouteObstacle       Referencia a la ruta en la instancia
├── Collider_001 [Obstacle]
└── ...                           73 cajas en este ejemplo
```

Los prefabs contienen mallas FBX reales, no sustitutos de primitivas Unity. El manifiesto define las cajas; el importador automático de modelos mantiene `addCollider=false` para evitar otra colisión redundante.

`RocketObstacleModelImporter` desactiva cámaras, luces y animaciones del modelo, importa normales, conserva escala de archivo y prepara materiales. `BuildPrefabs` crea/remapea los nueve materiales por nombre de origen y comprueba shader y envolvente.

La referencia a `RocketRoute` se asigna en las **instancias de escena**, en cada componente peligroso. No se presupone que un prefab reutilizable pueda guardar una referencia válida a una ruta de cualquier escena.

### 18.2. Migración vertical

`RocketVerticalRouteSetup.Apply`:

1. Comprueba modo de edición, manifiesto y revisión.
2. Rechaza cambios sin guardar antes de modificar la escena.
3. Localiza la raíz, nave, cinco balizas y tres recargas.
4. Conserva una copia de la escena guardada fuera de `Assets`.
5. Construye los prefabs, mueve/amplía triggers y registra overrides.
6. Reemplaza los once obstáculos anteriores identificados por nombre; no elimina indiscriminadamente objetos desconocidos.
7. Coloca las doce instancias Blender y asigna referencias.
8. Actualiza cubos de guía, muelle y límites.
9. Guarda la escena y escribe revisión aplicada y reporte de instalación.

Se utiliza un grupo independiente de Undo. Si falla la modificación de la jerarquía, se revierten las operaciones de ese grupo; no se descartan acciones previas del usuario. La construcción/importación de assets anterior al grupo no constituye una transacción completa de todos los archivos.

Una revisión ya aplicada se conserva. Antes de completarla, la preparación puede reconstruir sus prefabs; después retorna sin regenerar el nivel. **Regenerar únicamente un FBX no recalcula automáticamente las cajas de un prefab ya aplicado**: un cambio geométrico exige coordinar manifiesto, colliders y revisión o editar explícitamente con respaldo.

Los `.meta`, GUID y referencias de prefab evitan depender solo de rutas textuales o nombres visibles. `PrefabUtility.RecordPrefabInstancePropertyModifications` conserva cambios de posición, tamaño y enlaces que pertenecen a las instancias.

<a id="giro"></a>

## 19. Ajuste del giro y fundamentos físicos conservados

El usuario percibió una maniobra pesada. Se modificaron tres parámetros en el controlador, la escena y `CoheteJugador.prefab`, sin cambiar masa, damping, empuje total ni límites de desplazamiento.

| Parámetro | Perfil anterior | Perfil ágil |
| --- | ---: | ---: |
| `diferenciaEmpuje` | 0,65 | 0,8 |
| `velocidadAngularMaxima` | 1,2 rad/s | 1,6 rad/s |
| `respuestaDireccion` | 5/s | 8/s |
| Tiempo nominal 0→1 de dirección | 0,20 s | 0,125 s |
| Empuje colectivo | 28 N | 28 N |
| Linear / Angular Damping | 0,2 / 0,6 | 0,2 / 0,6 |
| Velocidades horizontal / ascenso / caída | 12 / 16 / 20 m/s | 12 / 16 / 20 m/s |

La respuesta nominal se integra en pasos físicos; no supone una duración exacta independiente de `fixedDeltaTime`. El límite angular sube **33,33 %**, pero la mejora real de cada maniobra depende de rampa, potencia, inercia y amortiguación.

El reparto sigue utilizando:

```text
fracción_i = 0,25 × [1 − dirección_suavizada × diferenciaEmpuje × signo(x_i)]
F_i        = empuje_total × potencia × fracción_i
τ          = Σ [(posición_i − centro_de_masa) × F_i]
```

Con dos motores por lado, las fracciones suman 1. A dirección completa, las potencias relativas pasan de aproximadamente 1,65/0,35 a 1,8/0,2. El cambio aumenta el momento diferencial, no el presupuesto colectivo de combustible.

Para brazos nominales de 0,21 m y 28 N, el momento ideal pasa de 3,822 a 4,704 N·m: **+23,08 %**. Las fuerzas siguen aplicándose mediante `AddForceAtPosition`, no con un giro gratuito del Transform o un servo de torque independiente del motor.

Se mantienen dos estados de Constraints: lanzamiento vertical, máscara 122; vuelo lateral XY con giro Z, máscara 56. El desbloqueo real comprueba aire, potencia y dirección, libera grados de libertad, recalcula inercia y despierta el cuerpo. El sondeo de suelo sigue usando la pose del Rigidbody e ignora triggers.

### Medición comparativa

Tras 0,65 s nominales de mando y empuje en la prueba controlada:

| Medición | Valor |
| --- | ---: |
| Perfil anterior | 1,164001107 rad/s |
| Perfil ágil | 1,484618902 rad/s |
| Mejora medida | 27,54 % |
| Límite del perfil ágil | 1,6 rad/s |

El menú `Aplicar giro agil sin guardar escena` modifica únicamente los tres campos en la nave abierta. No fuerza el guardado de cambios ajenos. La última validación se ejecutó en una copia temporal porque el Editor principal tenía una escena con modificaciones pendientes.

El antiguo reporte de 60 ciclos conserva su perfil de 1,2 rad/s y su revisión propia. Es evidencia de la fase de equilibrio, no una medición nueva del perfil ágil.

<a id="errores"></a>

## 20. Errores encontrados, diagnósticos y soluciones

La tabla separa fallos observados de medidas preventivas. No se presentan todos los riesgos como errores que necesariamente ocurrieron al jugador.

| Tipo | Problema / evidencia | Diagnóstico y solución |
| --- | --- | --- |
| Fallo observado | Un pórtico inicial invadía la zona B y provocaba choque al probar la meta fuera de orden | Se revisó la geometría física, no solo el dibujo del marco; se reorganizó la abertura y se apartaron elementos que bloqueaban llegada |
| Fallo observado | Consulta de despeje detectó `Portico_02/Pilar_D` cerca de (37,45;18,83) en el recorrido anterior | Se amplió el paso y se añadió validación de espacio para todos los hulls; los portales finales usan abertura vertical en XZ |
| Diseño corregido | Ruta horizontal poco apropiada para desplazamiento lateral lento | Rediseño a ascenso de 96 m, cambios X pequeños, balizas de 14 m y recogida de 10 m |
| Fallo observado | `AttributeError: 'NoneType' object has no attribute 'color'` al preparar presentación Blender | La escena vacía no tenía World; se crea `Voxel_World` antes de asignar color |
| Fallo observado | Antena, soportes o franjas delgadas desaparecían | Redondeo independiente de extremos podía dejar cero celdas; se calcula cantidad de celdas y origen cuantizado |
| Fallo observado | Roca importada con centro X=−0,25 y manifiesto con +0,25 | Diferencia de convención de coordenadas; se transforma X de los centros del manifiesto |
| Solución descartada | Rotar 180° el visual corregía X pero invertía Z del portal | Se retiró la compensación de rotación y se mantuvieron las transformaciones originales del importador |
| Fallo del verificador | Cero modelos/instancias al consultar metadatos de prefab en Play Mode | Se verifican rutas de los Mesh assets FBX y existencia de los seis prefabs, además del conteo de instancias |
| Fallo del verificador | Comparación inicial registraba velocidad angular cero en ambos perfiles, aun con entrada y potencia | El helper de teletransporte omitía la rama normal de desbloqueo/inercia; el ensayo ahora parte de restricciones verticales y deja que el controlador libere/recalcule como al usar A/D |
| Protección de trabajo | Validación automática pendiente porque la escena abierta estaba modificada | No se forzó guardar o descartar; se ejecutó en copia temporal y se añadió aplicación limitada de los tres valores de giro en memoria |
| Ajuste de sensación | Giro percibido pesado | Diferencia 0,8, límite 1,6 rad/s y respuesta 8/s; comparación nativa registra mejora de 27,54 % |
| Prevención | Comparar el tag de un collider hijo no identifica necesariamente al jugador | Resolución por `attachedRigidbody`, `CompareTag(Player)` y `NaveController` en la raíz |
| Prevención | Seis hulls podían repetir recogida, checkpoint o fallo | Banderas locales y estado global impiden consumir o avanzar varias veces |
| Prevención | Recarga desperdiciada con depósito lleno | Se consume solo cuando la API devuelve una restauración positiva; `Stay` permite recoger después |
| Prevención | Combustible recuperado pero motor todavía enclavado como agotado | `RestaurarCombustible` elimina el enclavamiento cuando la cantidad final es positiva |
| Prevención | Acceso a `transform.parent.name` sin padre | Mensaje con fallback al nombre del objeto |
| Prevención | Asignar `Finish` a una plataforma podía interpretarse como victoria automática | La victoria depende del componente de checkpoint y del orden, no de cualquier tag Finish |
| Prevención | Una caja envolvente del portal taparía su hueco | Partición exacta de la ocupación en múltiples cajas sólidas |
| Prevención | Referencias de ruta cambiadas por código no persistían como overrides de prefab | Registro explícito con `PrefabUtility.RecordPrefabInstancePropertyModifications` |
| Prevención | Reinicio con depósitos destruidos no podía restaurarlos fácilmente | Se desactivan y reactivan, con estado conservado en el array de recargas |

### Advertencias y problemas externos que no se presentan como corregidos

- Blender emitió una advertencia de deprecación sobre `Material.use_nodes` para una versión futura. La ejecución con Blender 5.2.2 funcionó; no se certificó compatibilidad con Blender 6.
- En ejecuciones batch se observó un `ArgumentOutOfRangeException` del indexador QuickSearch de Unity. No se cambió ese paquete ni se atribuyó el aviso al controlador; el resultado específico de las pruebas se determinó mediante su reporte final.
- Avisos de licenciamiento, gráficos o serialización del entorno no equivalen por sí solos a fallos lógicos del juego. Tampoco se afirma que el log completo haya quedado libre de advertencias.

La corrección del ensayo de giro es especialmente importante: se arregló el **procedimiento de prueba**, no se añadió torque artificial al juego para obtener un PASS ni se relajó el requisito de mejora angular.

<a id="pruebas"></a>

## 21. Validación y resultados medidos

### 21.1. Tres capas complementarias

| Capa | Fuente principal | Qué demuestra |
| --- | --- | --- |
| Blender | `../ObstaculosVoxel/blender_validation.json` | Seis fuentes, ida/vuelta FBX, dimensiones, vértices, sombreado plano y partición de cajas |
| Instalación | `Assets/CoheteVoxel/Route/BlenderObstacles/installation_status.json` | Migración aplicada con seis modelos, doce instancias, 261 colliders y respaldo registrado |
| Ejecución Unity | `Assets/CoheteVoxel/Route/route_validation.json` | 50 comprobaciones de configuración, contactos, progreso, recarga, reinicio, ascenso y giro |

### 21.2. Qué hace la suite de Unity

1. Abre la escena guardada y entra a Play Mode, sin descartar escenas modificadas.
2. Revisa referencias, tags, tipos de collider, dimensiones y trazado.
3. Comprueba seis fuentes FBX distintas y doce instancias con los assets prefab correspondientes.
4. Consulta el corredor mediante `Physics.OverlapBox`, ignorando triggers y filtrando `Obstacle`.
5. Traslada temporalmente la nave a zonas seleccionadas para aislar secuencia, combustible y contactos reales.
6. Fuerza depósito vacío y estado agotado para verificar recuperación completa.
7. Comprueba meta fuera de orden, victoria, reposición y reinicio tras contacto sólido y límites.
8. Reinicia y usa un Gamepad virtual con empuje sostenido para completar el ascenso sin teletransportes.
9. Compara perfiles de giro usando la rama real de desbloqueo e integración física.
10. Retira el dispositivo virtual, escribe reporte y sale de Play Mode.

Los traslados del punto 5 son parte del laboratorio de pruebas, no una función del juego. El helper `Move` desactiva temporalmente la gravedad en esas fases aisladas y en la comparación de giro para controlar el escenario. La fase de ascenso continuo comienza con `Reiniciar`, que restaura la gravedad, y conserva el movimiento físico desde A hasta activar B. No se retiró la gravedad del juego para superar la prueba.

### 21.3. Despeje y espacio de maniobra

La consulta muestrea segmentos entre puntos cada 0,25 m, utiliza las seis plantillas de colisión de la nave, offsets laterales −4/0/+4 m y rotaciones Z −25/0/+25°. Los resultados respaldan espacio para maniobras suaves en esas muestras.

No es una prueba matemática de cada posición intermedia, de todos los ángulos dentro de un intervalo continuo ni de cualquier trayectoria del jugador. Tampoco comprueba automáticamente el tag de superficies seguras como si fueran peligrosas.

### 21.4. Resultados del reporte vigente

| Campo / resultado | Valor |
| --- | ---: |
| `status` | PASS |
| Comprobaciones registradas en `passed` | 50 |
| Checkpoints / recargas | 5 / 3 |
| Modelos Blender / instancias | 6 / 12 |
| Colliders peligrosos | 261 |
| `continuousAscentSeconds` | 6,767423152923584 s |
| `previousSteeringRate` | 1,1640011072158813 rad/s |
| `tunedSteeringRate` | 1,484618902206421 rad/s |

La prueba de ascenso verifica las cinco balizas, las tres recargas y deriva X menor de 0,01 m al subir recto. Su condición de altura comprueba la raíz por encima de 89 m: **B está nominalmente en Y=96, pero su trigger ocupa un volumen y puede ser alcanzado por la nariz antes de que el pivote llegue a 96**. Los 6,77 s no deben describirse como una medición exacta de llegada del centro del cohete a esa coordenada.

La comparación angular es una medición controlada, no una mejora garantizada del 27,54 % en toda maniobra. El tiempo depende de la simulación y no constituye un benchmark de rendimiento del dispositivo.

### 21.5. Procedencia y vigencia

La última suite se ejecutó en la copia temporal `/tmp/opencode/unity-steering-f8vrc8mx`; el log auxiliar fue `/tmp/opencode/unity-steering-validation.log`. El reporte incorporado al proyecto se contrastó con la salida JSON de esa ejecución. Esas rutas temporales no son dependencias del juego y pueden desaparecer.

Esta revisión documental lee el reporte almacenado; **no genera un nuevo PASS con fecha 2026-11-01**. Los marcadores `*_applied.txt` indican aplicación o intento de ejecución, según la herramienta, y no reemplazan el campo `status` del reporte. En particular, el marcador automático de validación se escribe antes de ejecutar la prueba.

<a id="archivos"></a>

## 22. Organización de archivos y herramientas de Editor

```text
LABB_IDSE/
├── CoheteVoxel/                         Fuentes y pruebas de la nave de la fase anterior
├── ObstaculosVoxel/                     NUEVAS fuentes, fuera de my-project
│   ├── Models/                         Seis .blend, seis .fbx y respaldos .blend1
│   ├── renders/                        Seis PNG de Blender
│   ├── scripts/
│   │   ├── generate_obstacles.py
│   │   └── validate_obstacles.py
│   ├── manifest.json
│   ├── blender_validation.json
│   ├── UnityBackup/                    Escenas previas a la migración
│   └── README.md
└── my-project/
    ├── Assets/
    │   ├── Escenas/SampleScene.unity
    │   ├── Scripts/
    │   │   ├── RocketRouteTags.cs
    │   │   ├── RocketRoute.cs
    │   │   ├── RocketRouteCheckpoint.cs
    │   │   ├── RocketFuelPickup.cs
    │   │   ├── RocketRouteObstacle.cs
    │   │   └── NaveController.cs        Control existente ampliado
    │   └── CoheteVoxel/
    │       ├── Editor/                 Instaladores, Inspector y validadores
    │       ├── Flight/CoheteJugador.prefab
    │       └── Route/
    │           ├── Prefabs/            Baliza, Meta_B, Recarga y primitivas históricas
    │           ├── Materials/          Ocho materiales básicos anteriores
    │           ├── README_RUTA.md
    │           ├── route_validation.json
    │           └── BlenderObstacles/
    │               ├── Models/         Seis FBX importados
    │               ├── Prefabs/        Seis prefabs de obstáculos
    │               ├── Materials/      Nueve materiales URP
    │               ├── manifest.json
    │               ├── installation_status.json
    │               └── *_requested.txt / *_applied.txt
    ├── ProjectSettings/TagManager.asset
    ├── INFORME_TECNICO_COMPLETO_COHETE_VOXEL.md
    └── INFORME_TECNICO_COMPLETO_TAGS_COLISIONES_RUTA_VOXEL.md
```

Jerarquía principal del nivel:

```text
Ruta_Voxel_A_B [RocketRoute]
├── 01_Balizas_Ordenadas                Cuatro intermedias y B
├── 02_Recargas_Combustible             Tres depósitos reactivables
├── 03_Obstaculos_Solidos               Doce instancias de prefabs Blender
├── 04_Guia_Visual_Sin_Collider         Cubos decorativos
├── Plataforma_B                       Muelle lateral seguro
└── rótulo A
```

### Menús de esta ampliación

```text
Tools > Cohete Voxel > Crear ruta A-B con colliders
Tools > Cohete Voxel > Importar obstaculos Blender y aplicar ruta vertical
Tools > Cohete Voxel > Validar ruta A-B en Play Mode
Tools > Cohete Voxel > Aplicar giro agil sin guardar escena
```

Los comprobadores automáticos esperan a que no haya compilación, importación ni Play Mode. La migración informa `WAITING_FOR_SAVE` si la escena está modificada. La validación no descarta cambios para poder abrir su escena de prueba.

Las clases dentro de `Editor` no forman parte del comportamiento del jugador compilado. El nivel ya instalado funciona con sus assets de `Assets`: no requiere abrir Blender, ejecutar Python ni acceder a `/tmp` durante una partida.

<a id="reproduccion"></a>

## 23. Reproducción y ampliación del trabajo

### 23.1. Generar y validar los obstáculos

Desde `LABB_IDSE/ObstaculosVoxel`:

```bash
blender -b --python-exit-code 1 --python scripts/generate_obstacles.py
blender -b --python-exit-code 1 --python scripts/validate_obstacles.py
```

**Precaución:** la generación vuelve a escribir sus modelos, renders y manifiestos de destino. Conservar aparte las ediciones manuales o incorporarlas al generador antes de regenerar. El script asume un directorio hermano llamado `my-project`; si se renombra la estructura, debe ajustarse esa ruta.

`--python-exit-code 1` permite detectar errores del script en el proceso Blender, en lugar de depender únicamente de mensajes o del código de salida predeterminado de la aplicación.

### 23.2. Revisar la integración Unity

1. Guardar voluntariamente los cambios de escena que se quieran conservar y salir de Play Mode.
2. Ejecutar `Assets > Refresh` si los FBX o scripts no aparecen actualizados.
3. Abrir `Assets/Escenas/SampleScene.unity`.
4. Usar el menú de importación/migración si la revisión aún no se aplicó.
5. Revisar `installation_status.json`, vínculos de ruta y tags.
6. Probar vuelo, recarga, impacto y llegada; ejecutar la suite para obtener un reporte nuevo.

Una revisión ya aplicada no reconstruye todo el nivel. No es necesario borrar marcadores, prefabs o jerarquías para jugar; hacerlo sin revisar su función puede perder ajustes o dejar datos visuales y físicos desincronizados.

### 23.3. Suite en consola

Con el Editor de ese proyecto cerrado, o sobre una copia temporal independiente:

```bash
Unity -batchmode -nographics -projectPath /ruta/my-project \
  -executeMethod CoheteVoxelTools.RocketRouteValidation.InstallAndValidate \
  -logFile /ruta/unity-route-validation.log
```

No añadir `-quit`: la suite entra a Play Mode y termina por sí misma, con código de salida 0/1 según su resultado. Una copia nueva puede tardar en importar los paquetes antes de empezar; esa demora no es el tiempo de simulación del ascenso.

No abrir simultáneamente dos instancias sobre el mismo directorio de proyecto. La copia de prueba permite conservar una sesión principal con cambios pendientes, pero necesita sus assets, paquetes/configuración y un entorno Unity capaz de ejecutarla.

### 23.4. Ampliar el nivel sin romper la lógica

| Cambio | Configuración necesaria |
| --- | --- |
| Nueva baliza | Prefab y trigger, referencia a `RocketRoute`, incorporación al array `puntos` en el orden deseado |
| Nueva recarga | Trigger, tag `FuelPickup`, cantidad, hijo visual, referencia a ruta y alta en el array `recargas` para su reposición |
| Nuevo obstáculo | FBX/prefab, cajas sólidas, tag `Obstacle` en cada caja y script con referencia a ruta |
| Nuevo recorrido | Posiciones y límites; revisar espacio físico y actualizar guía decorativa |
| Cambio geométrico Blender | Regenerar datos de colisión y mantener manifiesto/prefab coherentes, no solo sustituir la apariencia |
| Cambio de giro | Tres campos del controlador; conservar coherencia entre instancia y prefab |

Los scripts `RequireComponent(BoxCollider)` garantizan la presencia del tipo de componente al añadirlos, pero no sustituyen toda la configuración. En una incorporación manual se deben comprobar `Is Trigger`, tags, referencias y tamaños.

La suite actual espera expresamente cinco puntos, tres recargas, seis modelos, doce instancias y la meta a Y=96. Si se amplía el diseño, también deben actualizarse esas expectativas; un FAIL por cambiar deliberadamente el inventario no implica necesariamente un fallo del nuevo juego.

<a id="limites"></a>

## 24. Respaldos, límites y conclusiones

### 24.1. Conservación del trabajo

El respaldo registrado en la instalación final es:

`../ObstaculosVoxel/UnityBackup/SampleScene_before_vertical_20261028_190511.unity`.

También se conservaron respaldos de los intentos de importación de las 18:59:51 y 19:02:25 del mismo día. Los `.blend1` corresponden al mecanismo de copia de Blender. Los modelos originales del cohete y los prefabs primitivos no se eliminaron como parte de la migración final.

Para el ajuste de giro se conservaron cambios pendientes del Editor: se editaron los campos solicitados y se validó sobre copia temporal. Esta elaboración documental tampoco guarda escenas, modifica scripts ni revierte los cambios ya existentes del proyecto.

### 24.2. Límites del resultado

- El recorrido se controla manualmente en XY; no existe navegación automática ni vuelo libre de seis grados de libertad.
- Los checkpoints validan orden de superposición, no dirección de cruce, centrado exacto o aterrizaje.
- Los triggers amplios permiten completar el nivel subiendo recto. No se certifica dificultad ni necesidad de esquivar por ambos lados.
- Las consultas de corredor son muestras discretas; no garantizan despeje para cualquier ángulo, velocidad o maniobra entre muestras.
- La identificación admite una nave asignada por ruta. No se desarrolló lógica multijugador ni resolución entre varias rutas simultáneas.
- `Obstacle` clasifica y filtra consultas, pero el fallo también necesita su componente configurado. Ningún tag sustituye los callbacks y referencias.
- Si meta e impacto ocurren en el mismo paso, no hay una política especial de prioridad documentada; las guardas de estado evitan procesar nuevamente un intento ya terminado.
- La partición de cajas representa la ocupación voxel de los obstáculos; los seis hulls de la nave siguen siendo proxies, no una colisión individual de cada voxel del cohete.
- No se desarrollaron daño gradual, explosiones, puntuación, guardado de progreso ni reaparición en el último checkpoint.
- El HUD es una ayuda básica. No se hizo una interfaz final adaptable a todos los dispositivos, ni controles táctiles nuevos.
- Las pruebas emplean dispositivos virtuales y física nativa. No certifican todos los teclados, mandos físicos, tasas de cuadros o plataformas de destino.
- Las imágenes incluidas son renders Blender. No se presentan como capturas nativas de Unity ni como prueba de rendimiento gráfico.
- No se realizó benchmark final de CPU/GPU; 261 colliders estáticos no equivalen a una medición de coste universal.
- Los JSON son evidencia reproducible de una ejecución, no una certificación firmada e inmutable. Pueden sobrescribirse al volver a validar.

### 24.3. Conclusiones

1. El uso correcto de tags requiere conocer **qué GameObject los posee**. Resolver el Rigidbody desde un collider hijo permitió identificar de forma consistente a la nave compuesta.
2. Separar triggers de contactos sólidos permitió reutilizar el mismo jugador para recoger recursos, registrar progreso e impactar obstáculos sin confundir sus respuestas.
3. Las banderas locales y el estado global hicieron las interacciones resistentes a callbacks repetidos.
4. La ruta se adaptó al movimiento existente, en vez de forzar grandes desplazamientos laterales o sustituir la física por un recorrido automático.
5. Compartir ocupación voxel entre malla y colisión preservó huecos y permitió importar obstáculos editables desde Blender con datos verificables.
6. La combinación de lectura estática, reimportación, consultas geométricas, contactos reales y ascenso continuo ofrece evidencia más sólida que una escena visualmente correcta.
7. La documentación distingue código de juego, errores de herramientas y problemas del procedimiento de prueba. El resultado final respaldado es una ampliación funcional con **50 comprobaciones PASS**, no una promesa de ausencia absoluta de defectos.

---

<a id="anexo-pruebas"></a>

## Anexo A. Las 50 comprobaciones de Unity

Transcripción funcional del array `passed` del reporte vigente:

1. Ruta cargada en SampleScene.
2. Cinco balizas, tres recargas y colliders sólidos variados.
3. Primer tramo ascendente con desplazamiento lateral suave.
4. Baliza 1 amplia, de 14 m.
5. Segundo tramo ascendente con desplazamiento lateral suave.
6. Baliza 2 amplia, de 14 m.
7. Tercer tramo ascendente con desplazamiento lateral suave.
8. Baliza 3 amplia, de 14 m.
9. Cuarto tramo ascendente con desplazamiento lateral suave.
10. Baliza 4 amplia, de 14 m.
11. Tramo final ascendente con desplazamiento lateral suave.
12. Baliza B amplia, de 14 m.
13. Recarga 1 con recogida lateral amplia.
14. Recarga 2 con recogida lateral amplia.
15. Recarga 3 con recogida lateral amplia.
16. Meta vertical nominal a Y=96 m.
17. Seis modelos FBX Blender distintos y doce instancias con sus prefabs disponibles.
18. Tag Player en la raíz del Rigidbody.
19. Trigger de Baliza 1.
20. Trigger de Baliza 2.
21. Trigger de Baliza 3.
22. Trigger de Baliza 4.
23. Trigger de B.
24. Tag y trigger de Recarga 1.
25. Tag y trigger de Recarga 2.
26. Tag y trigger de Recarga 3.
27. Todos los obstáculos tienen tag Obstacle y BoxCollider sólido.
28. Corredor libre en muestras de 0,25 m, offsets −4/0/+4 m y giros −25/0/+25°, con seis hulls.
29. Meta fuera de orden rechazada mediante trigger real.
30. Primer checkpoint activado por el collider compuesto.
31. Segundo checkpoint activado.
32. Recarga por trigger restaura el depósito vacío y desactiva el pickup.
33. Recarga desbloquea el motor agotado.
34. Múltiples colliders no duplican la recarga.
35. Combustible limitado a la capacidad máxima.
36. Cantidades inválidas de recarga rechazadas.
37. Tercer checkpoint activado.
38. Depósito lleno no desperdicia el potenciador.
39. Cuarto checkpoint activado.
40. B completa la ruta ordenada y detiene motores.
41. Reinicio restaura vuelo y progreso.
42. Reinicio repone recargas y balizas.
43. Colisión física con obstáculo registra choque.
44. Choque reinicia automáticamente desde A con combustible.
45. Salir de límites falla el intento.
46. Ascenso continuo A → B con mando virtual y física real, sin teletransportes.
47. Ascenso continuo cruza cinco balizas y recoge tres recargas.
48. El trazado permite ascender recto, sin maniobras laterales obligatorias.
49. Perfil ágil gira más rápido que el anterior tras 0,65 s nominales de empuje.
50. Giro ágil respeta el límite angular configurado.

Son cincuenta aserciones de una suite con varias fases; no cincuenta campañas independientes ni cincuenta partidas manuales completas.

<a id="anexo-funciones"></a>

## Anexo B. Catálogo de scripts y funciones

| Archivo | Funciones/API relevantes | Responsabilidad |
| --- | --- | --- |
| [RocketRouteTags.cs](Assets/Scripts/RocketRouteTags.cs) | Constantes; `FindShip` | Identificación común y taxonomía |
| [RocketRoute.cs](Assets/Scripts/RocketRoute.cs) | `Configure`, `OnEnable`, `Start`, `OnDisable`, `ResetRoute`, `Update`, `TryReach`, `CanCollect`, `NotifyFuel`, `Crash`, `OnGUI`, `OnDrawGizmosSelected` | Coordinación del nivel y presentación básica |
| [RocketRouteCheckpoint.cs](Assets/Scripts/RocketRouteCheckpoint.cs) | `Configure`, `OnTriggerEnter`, `OnTriggerStay`, `Check`, `SetReached` | Checkpoints y materiales de estado |
| [RocketFuelPickup.cs](Assets/Scripts/RocketFuelPickup.cs) | `Configure`, `Update`, `OnTriggerEnter`, `OnTriggerStay`, `TryCollect`, `ResetPickup` | Recarga consumible y reposición |
| [RocketRouteObstacle.cs](Assets/Scripts/RocketRouteObstacle.cs) | `Configure`, `OnCollisionEnter` | Respuesta al impacto sólido |
| [NaveController.cs](Assets/Scripts/NaveController.cs) | Nuevas `RestaurarCombustible`, `DetenerVuelo`, `CombustibleActual`, `CombustibleMaximo`, `VueloHabilitado`; ampliación de `Reiniciar`, `Update` y `FixedUpdate` | Integración con vuelo existente |
| [RocketRouteSetup.cs](Assets/CoheteVoxel/Editor/RocketRouteSetup.cs) | `Install`, `InstallBase`, `BuildPrefabs`, `Group`, `Block`, `Hazard`, `Place`, `PlaceObstacle`, `Guide`, `Label`, `MakeMaterial`, `EnsureTags`, `EnsureFolder` | Bootstrap de primitivas, tags y ruta base |
| [RocketVerticalRouteSetup.cs](Assets/CoheteVoxel/Editor/RocketVerticalRouteSetup.cs) | `OnPreprocessModel`; `CheckRequest`, `Apply`, `BuildPrefabs`, `Place`, `BuildGuide`, `EnsureFolder`, `WriteStatus` | Importación FBX y migración vertical |
| [RocketRouteValidation.cs](Assets/CoheteVoxel/Editor/RocketRouteValidation.cs) | `CheckRequest`, `Run`, `InstallAndValidate`, `OnPlayMode`, `Check`, `Move`, `Tick`, `Finish`, `ReadSteering`, `StartSteeringTrial`, `CheckCorridor`, `CheckVerticalLayout`, `CheckBlenderModels` | Suite de Play Mode y reporte |
| [NaveControllerInspector.cs](Assets/CoheteVoxel/Editor/NaveControllerInspector.cs) | `ApplyPendingSteeringPreset`, `ApplyAgileSteering`, `OnInspectorGUI` | Aplicación limitada del perfil e inspección en vivo |
| [generate_obstacles.py](../ObstaculosVoxel/scripts/generate_obstacles.py) | `blender_point`, `box`, `build_cells`, `merged_colliders`, `mesh_from_cells`, `look_at`, `setup_preview`, `main` | Modelos, render, exportación, manifiesto y copia a Unity |
| [validate_obstacles.py](../ObstaculosVoxel/scripts/validate_obstacles.py) | `unity_bounds`, `check_bounds`, `main` | Fuentes, reimportación y partición de colisión |

Las clases físicas, entradas, cámara y efectos previos siguen documentadas en el informe del cohete. Esta tabla cataloga las ampliaciones relevantes sin atribuirles funciones que pertenecen a aquellos módulos.

<a id="anexo-evidencias"></a>

## Anexo C. Evidencias y revisión de fuentes

### C.1. Fuentes y resultados

| Evidencia | Archivo |
| --- | --- |
| Antecedente de la nave | [Informe del cohete](INFORME_TECNICO_COMPLETO_COHETE_VOXEL.md) |
| Versión Unity | [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt) |
| Paquetes | [manifest.json de Packages](Packages/manifest.json) |
| Tags personalizados | [TagManager.asset](ProjectSettings/TagManager.asset) |
| Escena guardada | [SampleScene.unity](Assets/Escenas/SampleScene.unity) |
| Perfil del prefab jugable | [CoheteJugador.prefab](Assets/CoheteVoxel/Flight/CoheteJugador.prefab) |
| Manifiesto de origen | [Manifest Blender](../ObstaculosVoxel/manifest.json) |
| Manifiesto copiado | [Manifest Unity](Assets/CoheteVoxel/Route/BlenderObstacles/manifest.json) |
| Validación de modelos | [blender_validation.json](../ObstaculosVoxel/blender_validation.json) |
| Instalación y respaldo | [installation_status.json](Assets/CoheteVoxel/Route/BlenderObstacles/installation_status.json) |
| Cincuenta comprobaciones y métricas | [route_validation.json](Assets/CoheteVoxel/Route/route_validation.json) |
| Guía resumida del nivel | [README_RUTA.md](Assets/CoheteVoxel/Route/README_RUTA.md) |
| Fuentes y exportaciones | [Models](../ObstaculosVoxel/Models/) |
| Prefabs de obstáculos | [Prefabs Blender](Assets/CoheteVoxel/Route/BlenderObstacles/Prefabs/) |
| Materiales importados | [Materials Blender](Assets/CoheteVoxel/Route/BlenderObstacles/Materials/) |
| Imágenes de presentación | [Renders Blender](../ObstaculosVoxel/renders/) |
| Respaldos de escena | [UnityBackup](../ObstaculosVoxel/UnityBackup/) |

En esta revisión se comprobaron iguales los manifiestos de origen y copia Unity. La suma de cajas por modelo e instancia concuerda con las 261 del reporte. Escena y prefab contienen el perfil 0,8 / 1,6 / 8; la regeneración difiere intencionalmente entre 0 y 5.

### C.2. Identificación de la revisión de código

SHA-256, primeros 16 caracteres, de las fuentes consultadas. Los números de línea pueden cambiar sin alterar el propósito de los módulos; los hashes identifican esta revisión, no una firma de autoría.

| Archivo | Hash |
| --- | --- |
| RocketRouteTags.cs | `08b97346e2ad0f08` |
| RocketRoute.cs | `10d15b81ec3da0d0` |
| RocketRouteCheckpoint.cs | `d594526538b7eba8` |
| RocketFuelPickup.cs | `71ca8b3390f96644` |
| RocketRouteObstacle.cs | `1340e9c71d54bdbf` |
| NaveController.cs | `f672790b3792ba42` |
| RocketRouteSetup.cs | `e930a19caf010287` |
| RocketVerticalRouteSetup.cs | `c0e8291505be08bf` |
| RocketRouteValidation.cs | `319a07943e420e6c` |
| NaveControllerInspector.cs | `c52cd8486b8288f9` |
| generate_obstacles.py | `ca5d74fb70f32c63` |
| validate_obstacles.py | `1517f73be667f0ab` |

Las fuentes y reportes primarios se conservan en carpetas del proyecto o sus directorios hermanos. Los logs temporales y el diagnóstico `Temp/rocket-steering-state.json` son auxiliares; no se debe basar una entrega académica exclusivamente en ellos.

<a id="anexo-diagnostico"></a>

## Anexo D. Guía de diagnóstico por síntoma

| Síntoma | Revisar en este orden |
| --- | --- |
| Una recarga no reconoce al cohete | Collider 3D → Rigidbody asociado → `Player` en la raíz → `NaveController` en ese cuerpo → referencia a ruta |
| Se atraviesa el depósito sin efecto | `Is Trigger`, objeto activo, capas, estado `Flying`, combustible no lleno y volumen de recogida |
| Una baliza no avanza | Orden del array `puntos`, nave asignada, referencia a ruta y bandera `Alcanzado`; no basta con renombrarla |
| Tocar B antes de tiempo no gana | Comportamiento correcto: deben registrarse los cuatro puntos anteriores |
| Un objeto con tag Obstacle no reinicia | Debe tener collider sólido y `RocketRouteObstacle` con ruta asignada en cada caja pertinente |
| El portal parece abierto pero bloquea | Revisar cajas individuales, origen/ejes, presencia de colliders extra y coherencia con el manifiesto |
| El impacto parece activar varias veces | Comprobar que todos los scripts consulten el mismo estado global y que el intento ya pase a `Crashed` |
| R no repone una recarga añadida | Incluirla en el array `recargas` y no destruirla en su callback |
| Restaura combustible pero no hay giro | Comprobar aire, potencia real, entrada, Constraints e inercia; una recarga no concede giro gratuito |
| Cambiar defaults C# no altera la nave existente | Unity conserva valores serializados; revisar instancia y prefab, no solo el inicializador del campo |
| Parámetros cambian al volver de Play | Guardar ajustes fuera de Play; los cambios de ejecución se descartan normalmente |
| El instalador no vuelve a generar todo | Revisar revisión aplicada y política idempotente; no es un regenerador destructivo automático |
| La validación no comienza con la escena modificada | Guardar voluntariamente o usar copia temporal; la protección evita descartar trabajo |
| Hay un PASS antiguo pero el proyecto cambió | Ejecutar nuevamente la suite y conservar el nuevo reporte; el marcador aplicado no demuestra éxito actual |

**Síntesis del aprendizaje:** detectar un contacto no basta. Una interacción fiable necesita volumen físico correcto, identificación de la entidad, referencias coherentes y reglas de estado que autoricen el efecto una sola vez.

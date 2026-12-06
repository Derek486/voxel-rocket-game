# Overborne

## Juego

Abre `game/` desde Unity Hub con **Unity 6000.6.0f1**. Abre la escena [`Overborne.unity`](game/Assets/Overborne/Escenas/Overborne.unity) y pulsa **Play**.

Empiezas a los mandos de **Outcast**, el carguero modular de Overborne. Pilota de A a B pasando por las balizas en orden. Las recargas reponen combustible durante el ascenso. Hay suministros recogibles en las plataformas A y B.

| Acción | Teclado y ratón | Mando |
| --- | --- | --- |
| Vuelo XY | WASD o flechas | Stick izquierdo |
| Boost (con dirección) | Shift | Gatillo derecho |
| Freno activo | Espacio | Gatillo izquierdo |
| Pulso de la nave (sigue la proa) | G o clic izquierdo | — |
| Entrar al camarote / salir al exterior, en tierra | F / E | — |
| Reiniciar | R | Start |
| Zoom / centrar cámara | Rueda / C | Cruceta vertical / pulsar stick derecho |

Suelta la dirección para que la nave desacelere por inercia mientras vuelve a quedar
horizontal. Para aterrizar, desciende hasta tocar una superficie y suelta el movimiento.
El perfil compartido de vuelo es `game/Assets/Overborne/Configuracion/NaveArcade.asset`.

## Ingeniería del carguero

1. Aterriza, pulsa **F** y acércate al terminal **Ingeniería**. Ábrelo con **E**.
2. Elige **Propulsión**, **Reactor**, **Casco**, **Bodega** o **Armamento**. Cada sistema sube de T1 a T5 por separado. El tier mostrado es el promedio entero: Outcast, Nomad, Drifter, Revenant y Overborne.
3. Gira el modelo 3D con los controles de la vista. Compara la pieza instalada con la siguiente, sus estadísticas y los materiales.
4. Si faltan materiales, usa **Bodega** para transferirlos desde la mochila. Cada espacio admite 10 unidades del mismo recurso. Desde la bodega también puedes usar cápsulas de combustible y kits de reparación.
5. Confirma en **Ingeniería**. La compra guarda la configuración junto con la bodega, combustible e integridad. Aumentar los máximos no repone combustible ni repara el casco.

Consulta la [implementación y validación de la nave](models/utilities/implementacion_nave.md) para ajustar costos, sustituir prefabs o ejecutar las pruebas.

## Developer Playground

En Unity, abre **Overborne → Abrir Developer Playground** o la escena
[`Overborne_DeveloperPlayground.unity`](game/Assets/Overborne/Escenas/Overborne_DeveloperPlayground.unity) y pulsa **Play**.
**F1** abre el panel de pruebas: teletransporte, vida y combustible, recursos, enemigos e IA, colliders, hitboxes, reinicios y telemetría.
La escena queda fuera del perfil de campaña. Para ejecutarla como jugador independiente, inclúyela en un perfil separado con **Development Build**.

| Prueba | Controles |
| --- | --- |
| A pie | WASD, Shift para correr, Espacio para saltar, E para interactuar, I para la mochila |
| Combate | Apunta con el ratón; clic izquierdo para golpear, derecho para disparar. R reaparece si caes |
| Nave | E en el embarque; WASD/flechas para volar, Shift para boost, Espacio para frenar, R para reiniciar |
| Dentro de la nave | I consulta el manifiesto desde los mandos. F, en tierra y con la nave estable, lleva al camarote |
| Camarote | E en Bodega abre el inventario de la nave; `⇄` mueve una unidad, **Todo** mueve la pila. Mueve combustible refinado a la bodega y pulsa **Usar** si el tanque admite recarga |
| Salida | E en la esclusa, o E desde los mandos con la nave aterrizada y la salida libre |
| Nave modular | **F1 → Nave modular** lleva a la galería T1–T5. En el bloque de herramientas de nave, elige un preset o combina categorías con `−` / `+` |
| Prueba de mejoras | **Materiales siguiente nivel** abastece la bodega de la categoría elegida; **Ingeniería** abre el flujo real de compra. **Guardar nave / Cargar nave** usa el guardado aislado del Playground |
| Prueba de vuelo y pulso | **Pilotar**, **F2** para telemetría y **G** para disparar. El blanco está a la izquierda de las balizas, a unos 7 m de altura. **Impacto 25** prueba mitigación |

**Flujo rápido:** recoge el mineral junto a la guía del hangar y comprueba la mochila con **I**.
Embarca, abre el manifiesto, ciérralo y entra al camarote con **F**. Interactúa con **Bodega**,
transfiere el mineral y sal por la esclusa. En **Combate**, prueba ambos ataques, el daño recibido
y **F1 → Estación actual** para repetir. En **Animaciones**, abre el visor con **E**.

El Playground usa al **Piloto Rebelde** a pie y el nuevo carguero en el Hangar. En
**Enemigos** están los seis androides penitenciales; usa **F1** para desactivar la IA o
desplegar una unidad por separado. **Combate** empieza con Watcher y Sentinel; los otros
cuatro se pueden activar desde el mismo panel. **Animaciones** permite revisar los clips del
piloto y de cada androide, además de la escotilla de la nave y la compuerta.

**Validación de vuelo:** en el Hangar, embarca y activa los vectores con **F2** sin bloquear
los mandos. El panel muestra estado, entrada, velocidad, proa, objetivo, reposo, giro y los
dos porcentajes de estabilización.

1. Sube, baja y vuela en diagonal. Suelta cada dirección: el vector de velocidad debe
   conservar su rumbo mientras se acorta y la proa regresa a horizontal.
2. Vuela a la izquierda, luego solo en vertical. Al soltar, la proa debe volver a la
   izquierda. Repite a la derecha y prueba una nueva dirección durante la estabilización.
3. Prueba Shift con y sin dirección. Suelta el movimiento durante boost y compara
   la distancia de parada con Espacio. En `Hovering`, verifica velocidad y giro cero.
4. A la altura de la recarga, vuela a la derecha y suelta la dirección antes de tocar
   la barrera cian. El contacto debe aparecer en el panel sin reiniciar la ruta.

Para añadir una estación, registra su punto de llegada y sus puntos de despliegue en
`game/Assets/Overborne/DeveloperPlayground/Editor/PlaygroundBuilder.cs`, luego usa
**Overborne → Regenerar Developer Playground**. La regeneración reemplaza el trazado y los assets generados.
Los componentes de personaje, combate, puertas y almacenamiento viven en `game/Assets/Overborne/Gameplay/`.

## Modelos

Abre los `.blend` directamente en Blender 5.3. Los atlas de los cohetes voxel están empaquetados en sus archivos.

| Carpeta | Contenido |
| --- | --- |
| [`models/cohete/`](models/cohete/) | Cohete original y cuatro variantes voxel. Expedición sigue disponible en el visor histórico de Animaciones. |
| [`models/utilities/ship/`](models/utilities/ship/) | Cinco GIF de referencia del carguero. Prefab, mallas y módulos en [`Gameplay/Content/Nave/`](game/Assets/Overborne/Gameplay/Content/Nave/). |
| [`models/ambiente/`](models/ambiente/) | Naturaleza (rocas, asteroide y cristales), estructuras (columna, portal, plataforma y terreno) y chatarra (satélite). |
| [`models/personajes/`](models/personajes/) | [Piloto Rebelde](models/personajes/piloto_rebelde/) del Playground y `Persona.blend`, prototipo editable. |
| [`models/enemigos/`](models/enemigos/) | [Androides penitenciales](models/enemigos/androides_penitenciales/): seis enemigos voxel articulados en Blender y GLB. |

Para actualizar un modelo usado en Unity, exporta su geometría a FBX desde Blender (sin luces ni cámaras) y reemplaza el FBX correspondiente en `game/Assets/Overborne/Cohete/Modelos/` o `game/Assets/Overborne/Ambiente/Obstaculos/Modelos/`. Conserva el `.meta` y los nombres y jerarquía de las mallas. Si cambias la silueta, revisa los colliders del cohete o del prefab del obstáculo.

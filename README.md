# Overborne

## Juego

Abre `game/` desde Unity Hub con **Unity 6000.6.0f1**. Abre la escena [`Overborne.unity`](game/Assets/Overborne/Escenas/Overborne.unity) y pulsa **Play**.

Pilota el cohete de A a B pasando por las balizas en orden. Las recargas reponen combustible durante el ascenso.

| Acción | Teclado y ratón | Mando |
| --- | --- | --- |
| Empuje | Espacio, W o ↑ | Gatillo derecho |
| Giro en vuelo | A/D o ←/→ | Stick izquierdo |
| Freno | S o ↓ | Gatillo izquierdo |
| Reiniciar | R | Start |
| Zoom / centrar cámara | Rueda / C | Cruceta vertical / pulsar stick derecho |

## Developer Playground

En Unity, abre **Overborne → Abrir Developer Playground** o la escena
[`Overborne_DeveloperPlayground.unity`](game/Assets/Overborne/Escenas/Overborne_DeveloperPlayground.unity) y pulsa **Play**.
**F1** abre el panel de pruebas: teletransporte, vida y combustible, recursos, enemigos e IA, colliders, hitboxes, reinicios y telemetría.
La escena queda fuera del perfil de campaña. Para ejecutarla como jugador independiente, inclúyela en un perfil separado con **Development Build**.

| Prueba | Controles |
| --- | --- |
| A pie | WASD, Shift para correr, Espacio para saltar, E para interactuar, I para la mochila |
| Combate | Apunta con el ratón; clic izquierdo para golpear, derecho para disparar. R reaparece si caes |
| Nave | E en el embarque; Espacio para empuje, A/D para giro con motor, S para frenar, R para reiniciar |
| Dentro de la nave | I consulta el manifiesto desde los mandos. F, en tierra y con la nave estable, lleva al camarote |
| Camarote | E en Bodega abre el inventario de la nave; `⇄` mueve una unidad, **Todo** mueve la pila. Mueve combustible refinado a la bodega y pulsa **Usar** si el tanque admite recarga |
| Salida | E en la esclusa, o E desde los mandos con la nave aterrizada y la salida libre |

**Flujo rápido:** recoge el mineral junto a la guía del hangar y comprueba la mochila con **I**.
Embarca, abre el manifiesto, ciérralo y entra al camarote con **F**. Interactúa con **Bodega**,
transfiere el mineral y sal por la esclusa. En **Combate**, prueba ambos ataques, el daño recibido
y **F1 → Estación actual** para repetir. En **Animaciones**, abre el visor con **E**.

Para añadir una estación, registra su punto de llegada y sus puntos de despliegue en
`game/Assets/Overborne/DeveloperPlayground/Editor/PlaygroundBuilder.cs`, luego usa
**Overborne → Regenerar Developer Playground**. La regeneración reemplaza el trazado y los assets generados.
Los componentes de personaje, combate, puertas y almacenamiento viven en `game/Assets/Overborne/Gameplay/`.

## Modelos

Abre los `.blend` directamente en Blender 5.3. Los atlas de los cohetes voxel están empaquetados en sus archivos.

| Carpeta | Contenido |
| --- | --- |
| [`models/cohete/`](models/cohete/) | Cohete original, cuatro variantes voxel y escena comparativa. `variantes/02_Actual/CoheteVoxel.blend` corresponde al modelo visual jugable. |
| [`models/ambiente/`](models/ambiente/) | Naturaleza (rocas, asteroide y cristales), estructuras (columna, portal, plataforma y terreno) y chatarra (satélite). |
| [`models/personajes/`](models/personajes/) | `Persona.blend`, reconstrucción editable del prototipo de cápsula y esfera de Unity. |
| [`models/enemigos/`](models/enemigos/) | [Androides penitenciales](models/enemigos/androides_penitenciales/): seis enemigos voxel articulados en Blender y GLB. |

Para actualizar un modelo usado en Unity, exporta su geometría a FBX desde Blender (sin luces ni cámaras) y reemplaza el FBX correspondiente en `game/Assets/Overborne/Cohete/Modelos/` o `game/Assets/Overborne/Ambiente/Obstaculos/Modelos/`. Conserva el `.meta` y los nombres y jerarquía de las mallas. Si cambias la silueta, revisa los colliders del cohete o del prefab del obstáculo.

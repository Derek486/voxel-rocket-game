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

## Modelos

Abre los `.blend` directamente en Blender 5.3. Los atlas de los cohetes voxel están empaquetados en sus archivos.

| Carpeta | Contenido |
| --- | --- |
| [`models/cohete/`](models/cohete/) | Cohete original, cuatro variantes voxel y escena comparativa. `variantes/02_Actual/CoheteVoxel.blend` corresponde al modelo visual jugable. |
| [`models/ambiente/`](models/ambiente/) | Naturaleza (rocas, asteroide y cristales), estructuras (columna, portal, plataforma y terreno) y chatarra (satélite). |
| [`models/personajes/`](models/personajes/) | `Persona.blend`, reconstrucción editable del prototipo de cápsula y esfera de Unity. |
| [`models/enemigos/`](models/enemigos/) | Reservada: el proyecto original no tenía modelos de enemigos. |

Para actualizar un modelo usado en Unity, exporta su geometría a FBX desde Blender (sin luces ni cámaras) y reemplaza el FBX correspondiente en `game/Assets/Overborne/Cohete/Modelos/` o `game/Assets/Overborne/Ambiente/Obstaculos/Modelos/`. Conserva el `.meta` y los nombres y jerarquía de las mallas. Si cambias la silueta, revisa los colliders del cohete o del prefab del obstáculo.

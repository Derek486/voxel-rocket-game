# Overborne · Piloto rebelde

[Vista previa](VistaPrevia.png) · [Modelo editable en Blender](Piloto_Rebelde.blend)

El traje **Rebelde** sigue [`Voxel Rebel Girl Walking Cycle.gif`](../../utilities/Voxel%20Rebel%20Girl%20Walking%20Cycle.gif). Las otras versiones conservan su rostro, coleta, pañuelo burdeos y equipo cian.

| Traje | Diseño | Exportación |
| --- | --- | --- |
| Rebelde | Chaqueta carbón, camiseta beige y pantalones cargo oliva | [GLB](Piloto_01_Rebelde.glb) |
| Exploradora | Chaqueta azul petróleo, bolsillos reforzados y polainas ocres | [GLB](Piloto_02_Exploradora.glb) |
| Chatarrera | Chaqueta óxido con parches, rodilleras y botas con puntera metálica | [GLB](Piloto_03_Chatarrera.glb) |
| Cabina | Chaqueta azul noche, puños cerrados y ribetes terracota | [GLB](Piloto_04_Cabina.glb) |

## Blender

- Abre el `.blend` en Blender 5.3 y cambia de traje con el selector de escenas. Las cuatro escenas comparten personaje, rig y acciones.
- La pose de reposo es una T. Para previsualizar un clip, selecciona `Piloto_Rig` y elige una acción en **Dope Sheet → Action Editor**. Las pistas del editor **Nonlinear Animation** están silenciadas para mantener la pose de reposo al abrir el archivo.
- Oculta o excluye `Extraíble · Gafas` o `Extraíble · Mochila` en el Outliner. En los GLB son los nodos `Gafas` y `Mochila`.

## Rig y animaciones

32 vóxeles de altura en reposo (1,60 m), origen en el suelo entre las botas y frente hacia `-Y` en Blender (`+Z` en glTF). El rig simétrico tiene 23 huesos con piezas rígidas articuladas; la coleta y el extremo del pañuelo tienen cadenas de dos huesos. Cada traje tiene 22 piezas y entre 2.048 y 2.152 triángulos, con sombreado plano y atlas de 16 × 16 empaquetados, filtrados por vecino más próximo.

Cada GLB incluye los 15 clips a 24 fps:

- **Locomoción:** `Idle`, `Walk`, `Run`, `Jump`, `Fall`, `Land`.
- **Acciones:** `Gather`, `Interact`, `Combat`, `Hit`.
- **Nave:** `Board`, `Exit`, `Cockpit_EnterSeat`, `Cockpit_Seated`, `Cockpit_Inventory`.

`Walk` y `Run` se reproducen en el sitio. `Jump`, `Board` y `Exit` animan `root`; al integrarlos, alinea la entrada y el asiento con la nave del juego. El asiento de la vista previa es ilustrativo.

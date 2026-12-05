# Overborne · Androides penitenciales

[Vista previa a escala](VistaPrevia.png) · [Seis modelos editables en Blender 5.3](Penitential_Androids.blend)

Estas máquinas aún ejecutan las últimas órdenes de una civilización caída. Las máscaras selladas, las aleaciones pétreas y las placas de tejido rígido identifican a la facción. Cada unidad lleva su directiva grabada: **cheurones hacia arriba** para autoridad y ejecución, **hacia abajo** para deber y penitencia. Las franjas apiladas marcan rango o responsabilidad; las franjas opuestas se mantienen separadas y señalan directivas simultáneas.

| Unidad | Diseño y movimiento | Cheurones | Altura | Exportación |
| --- | --- | --- | ---: | --- |
| **Penitent Watcher** | Patrulla compacta con visor cian, capucha de aleación y tabardo corto. Marcha contenida y barrido de cabeza. | 1 abajo | 1,60 m | [GLB](Penitent_Watcher.glb) |
| **Penitent Censer** | Unidad de apoyo con doble reactor dorsal y linterna suspendida. Alza la reliquia y dispersa partículas violetas. | 2 abajo | 2,00 m | [GLB](Penitent_Censer.glb) |
| **Penitent Flagellant** | Atacante enjuto e inclinado, con látigos de segmentos magenta. Retrae un brazo antes de la embestida y el latigazo. | 1 arriba | 1,95 m | [GLB](Penitent_Flagellant.glb) |
| **Penitent Archon** | Comandante con manto burdeos, núcleo cian y halo de fragmentos giratorios. Ordena con un gesto deliberado. | 3 arriba y 1 abajo, separados | 2,75 m | [GLB](Penitent_Archon.glb) |
| **Floating Sentinel** | Máscara levitante con núcleo magenta y placas en órbita. Escanea el entorno y se inclina al avanzar. | 1 arriba y 1 abajo, separados | 2,00 m | [GLB](Floating_Sentinel.glb) |
| **Mechanical Martyr** | Bruto de hombros anchos, puños pesados, cadenas articuladas y reactores cian. Anticipa el impacto con un alzado de ambos brazos. | 2 arriba y 2 abajo, en placas separadas | 2,25 m | [GLB](Mechanical_Martyr.glb) |

La altura se mide desde el suelo en reposo e incluye halos, reactores y la separación del suelo del centinela. Cada vóxel mide **5 cm**, igual que en el [piloto rebelde](../../personajes/piloto_rebelde/README.md).

## Modelos y animaciones

- El `.blend` tiene una escena por unidad. Selecciona el rig de la escena y elige su acción en **Dope Sheet → Action Editor**. Las pistas NLA quedan silenciadas al abrir para mostrar la pose neutra. Usa **Home** en el visor para encuadrar el modelo al cambiar de escena.
- Cada GLB contiene **`Idle`**, **`Move`**, **`Attack`**, **`Hit`** y **`Destroy`**, a **24 fps**. `Idle` y `Move` son ciclos; `Move` se reproduce en el sitio. `Attack` representa la acción visual de cada rol, incluido el pulso de apoyo del Censer. `Destroy` termina en el suelo.
- Las piezas rígidas están vinculadas a articulaciones independientes. Tabardos, mantos, eslabones, látigos, halos, placas flotantes y equipos se pueden posar por separado. El movimiento de núcleos, celdas y partículas representa la pulsación de energía.
- Entre **850 y 2.128 triángulos** por unidad, con caras planas y un atlas de **64 × 32 px** incorporado en cada archivo, con filtrado por vecino más próximo. Los materiales emisivos se ajustan por subsistema (visor, núcleos, armamento y equipo).
- El origen de `Root` está en el suelo. El frente apunta a **−Y en Blender** y **+Z en glTF**. Los GLB incluyen geometría y animaciones visuales.

Referencias de movimiento y silueta: [`models/utilities/enemies/`](../../utilities/enemies/).

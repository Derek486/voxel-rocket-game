# Cohete Voxel VX-01

Modelo procedural original generado localmente con Blender 5.2.2 LTS y Python, sin descargas, servicios externos ni dependencias de pago. Carpeta independiente del cohete anterior `../Cohete.blend`.

## Archivos

- `CoheteVoxel.blend`: proyecto original, textura empaquetada, geometría, estudio, luces y cuatro cámaras.
- `CoheteVoxel.fbx`: modelo para Unity, textura incluida y copia PNG externa.
- `CoheteVoxel.glb`: modelo glTF binario, materiales PBR y textura incluidos.
- `renders/`: frontal, lateral, superior e isométrica, 1000 × 1000 PNG.
- `textures/VX_PixelAtlas.png`: atlas pixelado de 128 × 64, ocho colores.
- `config.json`: semilla, tamaño de voxel, paleta, resolución y muestras.
- `scripts/generate.py`: construcción, optimización, exportación y render.
- `scripts/validate.py`: reimportación y comprobaciones automáticas de ambos formatos.
- `scripts/install_unity.py`: copia del FBX, textura y configurador al proyecto Unity.
- `unity/CoheteVoxelSetup.cs`: importador limitado a `Assets/CoheteVoxel`.
- `geometry_report.json`, `validation_report.json`: métricas y comprobaciones.
- `REVISION.md`: revisión visual y limitaciones de validación.

## Reproducir

Desde esta carpeta:

```bash
blender -b --factory-startup -noaudio -t 8 --python scripts/generate.py
blender -b --factory-startup -noaudio -t 4 --python scripts/validate.py
python3 scripts/install_unity.py ../my-project
```

La primera orden regenera los entregables de esta carpeta. No modifica los cohetes anteriores. La instalación sustituye únicamente nuestros tres archivos en `Assets/CoheteVoxel`; conserva sus `.meta` y los materiales/prefab ya creados. No añade objetos a ninguna escena existente.

Para iterar sin renderizar:

```bash
blender -b --factory-startup --python scripts/generate.py -- --skip-render
```

En ese caso los PNG anteriores NO se actualizan. Para una variante en otra carpeta:

```bash
blender -b --factory-startup --python scripts/generate.py -- --config config.json --output /tmp/cohete-variante
```

El validador y el instalador usan los archivos de la carpeta original; para validar o instalar una variante se debe copiar la estructura de scripts/configuración a su carpeta o regenerar la carpeta original con esa configuración.

## Modificar el diseño

`voxel_size` escala el modelo completo: 0.2 produce 6.2 × 6.2 × 9.4 metros. Mantener las ocho claves de `palette` y su orden; cambiar sus valores RGB entre 0 y 255. `seed` cambia la variación pixelada. `samples` y `render_resolution` controlan la presentación.

La forma se modifica en los bloques comentados de `generate.py`: fuselaje, cabina/ventanas, nariz, cuatro propulsores, aletas y equipamiento. `box` usa intervalos semiabiertos y `column` secciones cúbicas con esquinas escalonadas. `put` asigna un único propietario a cada voxel, evitando sólidos solapados. Los nombres identifican las piezas; `pivots` permite definir sus centros de animación.

## Geometría y animación

34 objetos de malla, 2.808 vértices antes de separar normales/UV para exportación y 4.692 triángulos. Unity puede informar más vértices por sus discontinuidades de normales, materiales y UV. No se utilizan modificadores de suavizado ni superficies curvas.

Se eliminan 51.602 caras interiores entre voxels de la misma pieza. Un algoritmo greedy fusiona rectángulos coplanares del mismo material y color. Se mantienen las tapas de contacto entre objetos distintos para que las piezas no queden abiertas al moverlas. No es una unión estática destructiva de todas las piezas.

`VX_01_Rocket` agrupa el modelo. Los cuatro objetos `10_Booster_*` llevan sus toberas y núcleos como hijos. Las ventanas siguen a `02_Cabin` y la antena a `04_Nose`. Las aletas `20_Fin_*` tienen pivotes en su base de unión. Las bisagras y los soportes permanecen en el conjunto principal. Son piezas preparadas para animación rígida; no se incluyen clips, esqueleto, colisiones ni lógica de vuelo.

Las uniones coplanares del mallado greedy pueden contener vértices en T; es una malla para un prop rígido, no una malla de subdivisión, simulación de fluidos o impresión 3D. La cabina tiene cristales opacos estilizados; no incorpora interior habitable.

## Unity 6 / URP

Ya se instalaron los archivos en `../my-project/Assets/CoheteVoxel`.

1. Vuelve al editor para que detecte los archivos. Si Auto Refresh está desactivado, usa **Assets > Refresh**.
2. El script de Editor genera cuatro materiales **Universal Render Pipeline/Lit** y `CoheteVoxel.prefab` automáticamente. Si hace falta, ejecuta **Tools > Cohete Voxel > Preparar materiales y prefab**.
3. Arrastra `Assets/CoheteVoxel/CoheteVoxel.prefab` a tu escena.

El importador configura textura **Point**, sin mipmaps ni compresión, normales importadas y unidades del archivo. Los materiales asignan base color, metalicidad, suavidad y emisión del núcleo. Las ventanas son opacas para evitar problemas de orden de transparencias. Puedes activar mipmaps si tu juego presenta aliasing a distancia, aunque cambiará la nitidez pixelada.

El configurador no sustituye materiales o prefabs que ya existan; así preserva tus ajustes. El prefab conserva una instancia del FBX y sus actualizaciones. La importación FBX está orientada a Unity; el GLB es un entregable adicional y requiere un importador glTF si se quiere usar directamente en Unity. No se instaló ningún paquete extra.

Se comprobó que el configurador C# compila contra las bibliotecas locales de Unity 6000.6.0f1. La prueba de importación por lotes no pudo abrir el proyecto porque Unity informó que ya estaba abierto en otra instancia. Por tanto, la creación del prefab y la apariencia dentro de Unity quedan pendientes de esa actualización del editor. Al ejecutar correctamente el configurador se generará `Assets/CoheteVoxel/import_validation.json`.

## Presentación y validación

La colección `STUDIO | presentation only` incluye plataforma, suelo, tres luces de área y cuatro cámaras ortográficas. Se renderiza con Cycles CPU. La cámara activa del `.blend` queda en isométrica. Las exportaciones contienen únicamente la colección del cohete, sin estudio.

`validation_report.json` confirma la reimportación FBX/GLB: nombres y número de objetos, jerarquía de propulsores, dimensiones, conteo de triángulos, UV, ausencia de caras degeneradas, volúmenes orientados positivos y ausencia de cámaras/luces. El GLB incluye textura embebida y sampler nearest. La iluminación de Unity depende de tu escena; no se espera una reproducción exacta del estudio de Blender.

# Familia de cohetes voxel

`CoheteVoxel_Variantes.blend` y el proyecto principal `../CoheteVoxel.blend` muestran los cuatro modelos al costado, con una escala común en metros, una base por modelo y rótulos. La cámara activa muestra la comparación isométrica; también hay cámaras frontal y superior.

| De izquierda a derecha | Alto, con antena | Ancho, con aletas | Triángulos | Piezas |
| --- | ---: | ---: | ---: | ---: |
| 01 Ligera | 3.770 m | 1.495 m | 2.172 | 33 |
| 02 Actual | 4.410 m | 1.890 m | 3.118 | 33 |
| 03 Expedición | 4.830 m | 2.170 m | 3.574 | 33 |
| 04 Robusta | 5.775 m | 2.625 m | 6.682 | 35 |

Ligera tiene fuselaje estrecho, pequeñas toberas inferiores y aletas de un voxel de espesor. Expedición añade un cuerpo más ancho y largo, bandas estructurales y aletas mayores. Robusta incorpora blindajes verticales, aletas de tres voxels de espesor y cuatro propulsores laterales compactos en el tercio inferior. Se mantienen los colores oscuros, curvas escalonadas, ventanas, rejillas y piezas independientes para animación.

Cada carpeta numerada contiene su modelo independiente `.blend`, `.fbx`, `.glb`, textura y métricas. `02_Actual` preserva el modelo anterior a la comparación como archivo independiente. Los FBX/GLB de cada carpeta exportan solo el cohete correspondiente, centrado en su propio origen; no contienen las bases, las luces o los otros cohetes.

Las imágenes están en `renders/isometrica.png`, `renders/frontal.png` y `renders/superior.png`. La vista lateral del conjunto no resulta útil por la alineación de los modelos; cada archivo individual conserva sus cuatro cámaras.

## Reproducir y modificar

Desde `CoheteVoxel`:

```bash
blender -b --factory-startup -t 8 --python scripts/generate_variants.py
blender -b --factory-startup -t 4 --python scripts/validate_comparison.py
python3 scripts/install_variants_unity.py ../my-project
```

Para reconstruir sin renderizar, añade `-- --skip-render` a la primera orden. Los PNG previos se conservan en ese caso. El generador reconstruye las variantes y la escena, por lo que los cambios manuales en esos entregables deben guardarse en otra copia antes de regenerar.

Los perfiles geométricos están en `scripts/variant_shapes.py`, diccionario `PROFILES`. Ahí se modifican radio, altura de cabina, punta, antena, extensión de aletas y propulsores. Las escalas físicas, posiciones y orden se definen en `scripts/generate_variants.py`, lista `profiles`. La configuración base proviene de `variantes/02_Actual/config.json`; cada ejecución escribe las configuraciones de las tres variantes. Todas comparten la misma paleta y atlas para reutilizar materiales en Unity.

El script `generate.py` sigue generando un solo cohete: ejecutarlo sobre la carpeta principal sustituye la escena comparativa por el modelo único. Ejecuta después `generate_variants.py` para recuperar la comparación.

## Unity

Los tres FBX nuevos están en `Assets/CoheteVoxel/Variants`. Usa **Assets > Refresh**. El helper de Editor crea los prefabs individuales y `Cohetes_Comparacion.prefab`, que contiene las cuatro opciones al costado. También puedes ejecutar **Tools > Cohete Voxel > Preparar variantes al costado**.

Arrastra `Assets/CoheteVoxel/Variants/Cohetes_Comparacion.prefab` a tu escena para ver los cuatro modelos juntos. Las nuevas variantes comparten los cuatro materiales URP del modelo actual. No se añadieron objetos a ninguna escena existente. El helper conserva los prefabs ya creados para respetar ajustes del usuario; si modificas la distribución, cambia las posiciones del prefab en el editor.

Validación: las tres variantes pasaron reimportación FBX/GLB (ver `validation_report.json` en cada carpeta). `comparison_validation.json` verifica cuatro modelos, piezas, dimensiones, mismo suelo y ausencia de solapamientos. Se inspeccionaron los tres renders comparativos. Ambos helpers C# compilan contra Unity 6000.6.0f1 (`../variants_unity_compile.log`). La ejecución y apariencia dentro del editor Unity quedan pendientes de su actualización; el helper escribe `Assets/CoheteVoxel/Variants/import_validation.json` cuando termina correctamente.

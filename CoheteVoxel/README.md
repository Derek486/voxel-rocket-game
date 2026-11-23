# Familia de cohetes voxel — V4

Abre `CoheteVoxel.blend` o `variantes/CoheteVoxel_Variantes.blend` para ver los cuatro modelos al costado, a escala común en metros. La familia pasa de un diseño claro y cuadrado a otro oscuro, grande y sobrio:

1. **Ligera:** marfil, acentos naranja, sección cuadrada y punta de terrazas anchas; estética más cercana a Minecraft.
2. **Actual:** gris claro azulado, cuerpo cuadrado con esquinas recortadas y punta escalonada.
3. **Expedición:** acero oscuro, sección circular rasterizada y más volumen.
4. **Robusta:** antracita, acentos apagados, refuerzos y propulsores laterales compactos.

Los originales `../Cohete.blend` y `../Cohete.blend1` se conservan. La familia oscura anterior está en `versions/family_v3/`; la primera entrega está en `versions/v1/`.

## Entregables

- `variantes/`: cuatro modelos individuales, cada uno en Blender, FBX y GLB, con textura y reportes de geometría/validación.
- `variantes/renders/`: comparaciones isométrica, frontal y superior actualizadas.
- `CoheteVoxel.fbx`, `CoheteVoxel.glb`, `textures/`: exportación individual del segundo modelo, sincronizada con `variantes/02_Actual`.
- `family_styles.json`: ocho colores sRGB por modelo. Cada variante tiene su propio atlas de 128 × 64 píxeles, con filtrado nearest y sin suavizado de normales.
- `config.json`: configuración del segundo modelo, escala física, semilla y parámetros de render.
- `scripts/variant_shapes.py`: perfiles geométricos, secciones y construcción de las piezas.
- `scripts/generate.py`: mallado greedy, materiales, exportación y estudio de un modelo individual.
- `scripts/generate_variants.py`: construcción de los cuatro modelos y escena comparativa.
- `scripts/validate.py`, `scripts/validate_comparison.py`: comprobación de exportaciones y de la escena.
- `unity/`: configuradores de importación para Unity 6 / URP.

Las piezas principales mantienen sus objetos y pivotes. Cada propulsor lleva su tobera y núcleo como hijos; las ventanas dependen de la cabina y la antena de la nariz. Se eliminan caras internas entre voxels de una misma pieza y se fusionan rectángulos coplanares. Se conservan tapas entre piezas para permitir animaciones rígidas. La malla puede tener vértices en T y está pensada para props de videojuegos, no subdivisión o impresión 3D. No incluye clips, colliders ni lógica de vuelo.

## Regenerar

Desde esta carpeta, utilizando únicamente Blender y Python locales:

```bash
blender -b --factory-startup -t 8 --python scripts/generate_variants.py
blender -b --factory-startup -t 4 --python scripts/validate_comparison.py
python3 scripts/install_unity.py ../my-project
python3 scripts/install_variants_unity.py ../my-project
```

La primera orden regenera los cuatro modelos, FBX/GLB, atlas y renders; además sincroniza la exportación individual principal con el segundo modelo. Añade `-- --skip-render` para conservar los PNG anteriores e iterar más rápido. Guarda tus modificaciones manuales en otra copia antes de regenerar.

Para generar una sola variante sin modificar la comparación:

```bash
blender -b --factory-startup --python scripts/generate.py -- --config variantes/01_Ligera/config.json --output /tmp/cohete-ligero
blender -b --factory-startup --python scripts/validate.py -- --root /tmp/cohete-ligero
```

Modifica colores en `family_styles.json`, dimensiones en `PROFILES` dentro de `variant_shapes.py` y escalas/posiciones en la lista `profiles` de `generate_variants.py`. La configuración base de render y semilla proviene de `config.json`. La regeneración de familia escribe los `config.json` individuales.

## Unity

Los archivos están instalados en `../my-project/Assets/CoheteVoxel`. Usa **Assets > Refresh**. Los helpers configuran materiales **Universal Render Pipeline/Lit**, texturas **Point**, sin mipmaps ni compresión, y normales importadas.

Cada variante usa su propia textura y cuatro materiales. El segundo modelo utiliza `Assets/CoheteVoxel/Materials`; los demás utilizan `Assets/CoheteVoxel/Variants/Materials/<nombre>`. Esto conserva la progresión clara a oscura dentro de Unity. Al detectar una nueva revisión de paletas, el helper actualiza los materiales existentes sin cambiar sus GUID.

Menú manual: **Tools > Cohete Voxel > Preparar variantes al costado**. Arrastra `Assets/CoheteVoxel/Variants/Cohetes_Comparacion.prefab` a tu escena para ver los cuatro juntos. Hay prefabs individuales y se respetan los prefabs existentes; los cambios de malla se transmiten mediante el FBX. No se añaden objetos a escenas existentes.

La importación y apariencia dentro del editor Unity quedan pendientes de su actualización; los helpers compilan contra las bibliotecas locales de Unity 6000.6.0f1. El helper escribe `Assets/CoheteVoxel/Variants/import_validation.json` al verificar materiales, texturas y piezas dentro de Unity.

Los GLB incluyen su textura y materiales PBR; usarlos directamente en Unity requiere un importador glTF, que no se instaló. El FBX es la vía preparada para este proyecto.

## Revisión

Se inspeccionaron las vistas isométrica, frontal y superior. Los cuatro FBX/GLB pasaron reimportación con nombres, jerarquías, dimensiones, UV y número de triángulos conservados. `variantes/comparison_validation.json` verifica cuatro modelos sin solapamientos, el mismo suelo, texturas independientes nearest y luminancia decreciente entre modelos. Consulta también `variantes/README.md`.

# Obstáculos voxel Blender → Unity

Fuentes editables **fuera de `my-project`**, en este directorio hermano. Blender 5.2.2 LTS; unidades en metros, voxels de 0,5 m, caras planas y caras internas eliminadas.

## Modelos

| Modelo | Fuente editable / exportación | Uso |
| --- | --- | --- |
| Roca estratificada | `Models/Roca_Estratificada.blend` / `.fbx` | Terrazas de roca y mineral |
| Asteroide mineral | `Models/Asteroide_Mineral.blend` / `.fbx` | Silueta voxel irregular, vetas cian |
| Columna fragmentada | `Models/Columna_Fragmentada.blend` / `.fbx` | Estratos, capitel y señal naranja |
| Portal de ascenso | `Models/Portal_Ascenso.blend` / `.fbx` | Marco horizontal con abertura para subir, no pared frontal |
| Satélite chatarra | `Models/Satelite_Chatarra.blend` / `.fbx` | Cuerpo, antena y paneles segmentados |
| Cristales voxel | `Models/Cristales_Voxel.blend` / `.fbx` | Tres cristales escalonados sobre roca |

Cada `.blend` incluye modelo, materiales, cámara y luces de presentación. Los FBX contienen solamente la malla, sin cámaras ni luces. Previsualizaciones: `renders/*.png`. Las copias `.blend1` son respaldos normales de Blender.

## Regenerar y comprobar

Desde este directorio:

```bash
blender -b --python-exit-code 1 --python scripts/generate_obstacles.py
blender -b --python-exit-code 1 --python scripts/validate_obstacles.py
```

La generación escribe fuentes y FBX aquí y copia solo FBX + `manifest.json` a:

`../my-project/Assets/CoheteVoxel/Route/BlenderObstacles/`

`manifest.json` registra dimensiones, paleta y cajas de colisión en coordenadas Unity: X lateral, Y vertical, Z profundidad. Las cajas son una partición exacta de los voxels ocupados; no tapan huecos, no se solapan internamente y no se crean miles de colliders individuales. El manifiesto incorpora la conversión de coordenadas FBX a Unity (−X de Blender, Z de Blender, −Y de Blender); no se utilizan escalas negativas ni rotaciones compensatorias adicionales en los prefabs.

`blender_validation.json` comprueba las seis fuentes, exportación/reimportación FBX, dimensiones métricas, sombreado plano, volumen y ausencia de solapamiento de cajas. No sustituye la comprobación de importación dentro de Unity.

## Integración Unity

Menú **Tools → Cohete Voxel → Importar obstáculos Blender y aplicar ruta vertical**.

- Prefabs: `Assets/CoheteVoxel/Route/BlenderObstacles/Prefabs/`.
- Modelos importados: `BlenderObstacles/Models/`.
- Nueve materiales URP: `BlenderObstacles/Materials/`.
- Doce obstáculos colocados, con 261 BoxColliders sólidos y tag `Obstacle`.
- Los prefabs contienen una instancia del FBX, no sustitutos hechos con primitivas Unity.
- Las recargas y balizas conservan sus scripts y tags anteriores.

La migración respalda la escena guardada en `UnityBackup/` antes de editarla. Si hay cambios sin guardar, espera o rechaza la operación: nunca cierra Unity ni descarta trabajo del Editor. Una revisión ya aplicada no se regenera automáticamente; los prefabs primitivos anteriores se conservan como assets, pero dejan de usarse en los obstáculos reemplazados.

## Ruta vertical y espacio de maniobra

| Punto | X | Y |
| --- | ---: | ---: |
| A | 0 | Posición inicial conservada |
| 1 | 0 | 12 |
| 2 + recarga | 3 | 30 |
| 3 + recarga | −2 | 50 |
| 4 + recarga | 3 | 72 |
| B | 0 | 96 |

Balizas de 14 m de ancho; recogida de combustible de 10 m. El recorrido solo se desplaza 5 m lateralmente entre balizas, mientras sube entre 18 y 24 m. Obstáculos mayormente a ambos lados; portales con 20 m de abertura lateral y 6 m de profundidad libre. Muelle B desplazado al costado para no bloquear la llegada desde abajo. El empuje, la velocidad y el giro del cohete no se cambian.

La validación Unity consulta los seis hulls del cohete cada 0,25 m sobre la guía, con desplazamientos laterales de −4/0/+4 m y giros de −25/0/+25°. Son muestras geométricas, no una garantía para cualquier trayectoria.

**Resultado final: PASS, 48 comprobaciones en Unity.** Incluye ascenso continuo A → B con mando virtual y física real, sin teletransportes, en aproximadamente 6,99 s: cinco balizas y tres recargas. No necesita desplazamientos laterales obligatorios. El pilotaje inclinado con A/D queda para revisión interactiva. Reporte: `../my-project/Assets/CoheteVoxel/Route/route_validation.json`.

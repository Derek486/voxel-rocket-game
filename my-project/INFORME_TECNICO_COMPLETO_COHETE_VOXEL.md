# Informe técnico completo: cohete voxel procedural de Blender a Unity

**Proyecto:** my-project · **Revisión documental:** 2026-10-27 21:11:04 (America/Lima)  
**Modelo jugable:** 02_Actual · **Prueba física vigente:** vertical-balance-4-steering / PASS

Documento del desarrollo realizado: modelos, variantes, materiales, scripts, integración, funciones, mecánicas, conceptos físicos, fallos, correcciones, pruebas, reproducción y límites del resultado. Es una fotografía del estado de archivos leído en esta revisión; no modifica el comportamiento del juego.

## Índice

- [1. Resumen y estado real de la implementación](#resumen)
- [2. Identificación, herramientas y alcance](#herramientas)
- [3. Requisitos iniciales y cómo se atendieron](#requisitos)
- [4. Punto de partida y evolución del diseño](#evolucion)
- [5. Familia final de modelos y progresión visual](#variantes)
- [6. Organización de archivos y entregables](#archivos)
- [7. Generación procedural de geometría en Blender](#generacion)
- [8. Componentes, pivotes y preparación para animación](#componentes)
- [9. Paletas, atlas pixelado y materiales](#materiales)
- [10. Escenas de presentación, cámaras y renders de Blender](#renders)
- [11. Exportación FBX/GLB y conservación de Blender](#exportacion)
- [12. Integración en Unity y jerarquía jugable](#integracion)
- [13. Física del objeto principal: gravedad, masa e inercia](#fisica)
- [14. Mesh Collider Convex y colisiones compuestas](#colliders)
- [15. Constraints y corredor vertical de lanzamiento](#constraints)
- [16. Damping, Drag y eliminación del giro artificial](#damping)
- [17. Propulsión colectiva y giro aéreo por motores](#motores)
- [18. Detección de suelo y corrección específica del fallo A/D](#suelo)
- [19. Combustible y estados del motor](#combustible)
- [20. Entradas, foco, reinicio y controles finales](#entradas)
- [21. Cámara de juego y encuadre durante la inclinación](#camara)
- [22. Audio y efectos visuales de los cuatro motores](#audiofx)
- [23. Arquitectura C# y funciones de ejecución](#arquitectura)
- [24. Herramientas de Editor, importación y automatización](#editor)
- [25. Pruebas realizadas y resultados actuales](#pruebas)
- [26. Evidencia nativa final del equilibrio y del giro](#resultados)
- [27. Errores, defectos, diagnósticos y correcciones](#errores)
- [28. Reproducción del flujo completo](#reproduccion)
- [29. Cómo modificar el proyecto y comprobar cada concepto](#modificacion)
- [30. Copias de seguridad, compatibilidad y conservación del trabajo](#backups)
- [31. Límites del resultado y verificaciones que no se afirman](#limites)
- [Anexo A. Inventario completo de scripts Python y comprobaciones](#anexo-python)
- [Anexo B. Inventario C# y catálogo de funciones](#anexo-csharp)
- [Anexo C. Índice de evidencias y fuentes del informe](#evidencias)
- [Anexo D. Glosario de conceptos utilizados](#glosario)

---

<a id="resumen"></a>

## 1. Resumen y estado real de la implementación

Se desarrolló un generador procedural de cohetes voxel con Blender y Python, se construyó una familia de cuatro variantes y se integró una de ellas como nave jugable en el proyecto Unity existente. La implementación incluye materiales pixelados, exportación FBX/GLB, presentación, importación URP, física, combustible, audio, entradas de teclado/mando, cámara, efectos de motores y herramientas de diagnóstico y validación.

**La variante jugable seleccionada es `02_Actual`: gris clara azulada, cuerpo cuadrado con esquinas recortadas y punta escalonada.** Las otras variantes se importaron como recursos y pueden compararse en Blender o mediante el prefab de comparación, pero no se agregaron como naves jugables simultáneas al nivel.

La última evidencia leída durante este informe ya registra **`PASS` en la prueba física nativa de Unity**, revisión `vertical-balance-4-steering`. Se completaron 60 ciclos y se comprobó que el giro se habilita en el aire con propulsión. Este resultado actualiza las notas anteriores que todavía indicaban pruebas pendientes o fallidas.

| Área | Estado comprobable |
| --- | --- |
| Modelos originales, referencia y variantes | Conservados; cuatro variantes generadas |
| Modelo elegido | 33 piezas de malla, 1.680 vértices geométricos y 2.664 triángulos |
| Exportaciones del elegido | FBX y GLB reimportados y validados |
| Materiales Unity | URP/Lit, atlas individuales y filtro Point |
| Integración | Escena SampleScene y prefab CoheteJugador |
| Física | Un Rigidbody principal y seis Mesh Colliders Convex activos |
| Control | Empuje colectivo y giro aéreo por empuje diferencial |
| Lógica y matemáticas | 20 comprobaciones de motor/reparto y cinco de sondeo: PASS |
| Simulación nativa | 60 ciclos: PASS en el último reporte |
| Registro en Play Mode | Existe una captura de estado con entrada efectiva 1 y giro −1,2 rad/s |
| Suite completa de eventos sintéticos en Play Mode | Implementada; no se encontró su reporte final `FlightValidation/playmode_report.json` |

Este informe diferencia implementación, pruebas automáticas, evidencia en ejecución y limitaciones. Un resultado de compilación o una prueba matemática no se presenta como equivalente a una prueba integral del teclado, del mando o de todos los escenarios de juego.

![Presentación individual del modelo seleccionado, renderizada en Blender](../CoheteVoxel/FlightPreview/cohete_jugador.png)

*La imagen es un render de Blender, no una captura de la física o de las llamas en Unity.*

<a id="herramientas"></a>

## 2. Identificación, herramientas y alcance

| Dato | Valor |
| --- | --- |
| Proyecto Unity | `/home/jcondorip/Desktop/UNSA/LABB_IDSE/my-project` |
| Carpeta de modelos y herramientas | `/home/jcondorip/Desktop/UNSA/LABB_IDSE/CoheteVoxel` |
| Escena de juego | `Assets/Escenas/SampleScene.unity` |
| Prefab jugable | `Assets/CoheteVoxel/Flight/CoheteJugador.prefab` |
| Blender instalado | 5.2.2 LTS |
| Python del sistema | 3.14.8 |
| Unity | 6000.6.0f1 |
| Render Pipeline | Universal Render Pipeline 17.6.0 |
| Entradas | Unity Input System 1.20.0 |
| Herramientas de comprobación C# | Mono/mcs incluidos en la instalación de Unity |
| Fecha de revisión del informe | 2026-10-27 21:11:04 — America/Lima |

Se utilizaron herramientas instaladas localmente: Blender, `bpy`, Python y su biblioteca estándar, Unity y las bibliotecas de Unity/Mono. El atlas se genera con `bpy.data.images`; no requiere Pillow. No se descargaron imágenes ni se utilizó generación de imágenes mediante servicios externos para construir los modelos.

El proyecto ya contenía paquetes como ProBuilder, AI Navigation, Timeline, Visual Scripting, UI y Test Framework. Su presencia en `Packages/manifest.json` no significa que se haya desarrollado un sistema nuevo con cada uno. El trabajo específico utiliza principalmente física 3D, Input System, URP, audio y APIs de Editor.

El resultado es un prototipo de vuelo **en el plano XY**, no un simulador orbital de seis grados de libertad. La geometría conserva el lenguaje voxel y el comportamiento utiliza fuerzas de Rigidbody.

<a id="requisitos"></a>

## 3. Requisitos iniciales y cómo se atendieron

| Requisito | Implementación y evidencia |
| --- | --- |
| Geometría cúbica y superficies escalonadas | Ocupación de voxels, secciones cuadradas/recortadas/circulares rasterizadas y mallas de caras planas. |
| Cabina, ventanas, fuselaje, cuatro propulsores, aletas y detalles | 33 piezas en la variante elegida; 35 en la robusta. |
| Paleta coherente y texturas pixeladas | Ocho roles de color por variante y atlas 128 × 64; Closest en Blender y Point en Unity. |
| Componentes independientes para animación | Objetos nombrados, pivotes de aletas y jerarquías cabina/ventanas y motor/tobera/núcleo. Sin clips pregrabados. |
| Eliminar caras internas innecesarias | Culling entre voxels del mismo propietario y unión greedy de superficies coplanares; tapas intencionales entre piezas animables. |
| Materiales compatibles con Unity | Principled BSDF/PBR exportable y reconstrucción/remapeo explícito a URP/Lit. |
| Escena de presentación | Plataforma, suelo, tres luces de área, cámaras ortográficas y galería comparativa. |
| Vistas frontal, lateral, superior e isométrica | Cuatro cámaras por modelo y cuatro renders históricos; galería final con tres renders comparativos y presentación individual seleccionada. |
| Revisión y corrección visual | Inspección de PNG; correcciones de toberas, volumen, silueta, paleta y separación de aleta/conducto. |
| FBX, GLB y Blender original | Archivos por variante; validación de reimportación y fuentes .blend conservadas. |
| Variantes al costado | Cuatro modelos sobre bases a escala común, con rótulos y colecciones separadas. |
| Integración con comportamiento del proyecto | Conservación del objeto Nave, su audio, combustible y física; sustitución del modelo visible y prefab jugable. |
| Mejorar entradas y cámara | Actions de teclado/mando, foco, reinicio, seguimiento suavizado, anticipación, zoom y encuadre del centro visual. |
| Evitar deriva si no se maniobra | Restricciones verticales, centro de masa centrado y corrección de deriva de contacto dentro del corredor inicial. |
| Convex, Constraints y Damping | Seis Mesh Colliders Convex, restricciones en el Rigidbody principal y Damping editable en Inspector. |
| Giro como resultado de motores | Cuatro AddForceAtPosition, reparto diferencial con combustible y control habilitado solo en aire y con empuje. |
| Corregir A/D sin respuesta | Sondas basadas en pose física, verificación de restricciones reales, recálculo de inercia y diagnóstico; última simulación nativa PASS. |

<a id="evolucion"></a>

## 4. Punto de partida y evolución del diseño

## 4.1. Archivos y comportamiento que ya existían

Se conservaron `../Cohete.blend`, `../Cohete.blend1` y `../Cohete.fbx`, situados junto al proyecto Unity. El archivo `Cohete.blend1` se abrió como referencia y se produjo una imagen de inspección en `../CoheteVoxel/reference/Cohete_blend1.png`.

La referencia tenía un cuerpo de aproximadamente 1,02 m de ancho y una envolvente global cercana a 1,96 × 1,96 × 4,26 m. Su lenguaje era esbelto, oscuro, con punta escalonada, antena y aletas pequeñas.

El proyecto Unity tenía una nave bajo el objeto `Nave`, un modelo importado `Assets/Formas/Cohete 1.fbx`, un controlador de empuje/giro, combustible regenerable, un AudioSource y una cámara de seguimiento. El controlador anterior aplicaba fuerza con Espacio y torque con A/D; la cámara copiaba directamente posición más offset, sin amortiguación.

El objeto principal provenía de una estructura de prefab existente y el modelo de cohete se había añadido como hijo. Se conservó ese objeto de juego y sus referencias. El reemplazo visual no consistió en borrar toda la nave y perder sus componentes.

## 4.2. Etapas

| Etapa | Cambios principales | Métrica representativa |
| --- | --- | --- |
| Primera propuesta | Casco marfil, naranja y cian; grandes depósitos laterales, aletas voluminosas y paneles salientes | 6,2 × 6,2 × 9,4 m; 34 piezas; 4.692 triángulos tras corregir las toberas |
| Versión esbelta | Proporciones basadas en Cohete.blend1; depósitos retirados; cuatro motores bajo el cuerpo; sección circular voxel; paleta oscura | 1,89 × 1,89 × 4,41 m; 33 piezas; 3.118 triángulos |
| Primera familia | Ligera, actual, expedición y robusta, inicialmente oscuras y más redondeadas | Variantes archivadas en versions/family_v3 |
| Progresión de materiales/formas | Ligera marfil y cuadrada, segunda clara con esquinas recortadas, expedición oscura y robusta antracita | Atlas y materiales independientes para cada variante |
| Corrección geométrica final | Conducto y clips posteriores respetan las celdas de aletas y bisagras | Elegida: 2.664 triángulos; ocupación simétrica exacta |
| Integración y física | Modelo único jugable, colliders, entradas, cámara, combustible/audio y después empuje diferencial | Última prueba nativa: 60 ciclos y giro aéreo PASS |

Las cifras históricas no deben confundirse con las actuales. Los reportes antiguos, las copias de seguridad y algunos renders representan versiones anteriores.

<a id="variantes"></a>

## 5. Familia final de modelos y progresión visual

Las dimensiones incluyen la antena y las aletas. Los vértices corresponden a la malla geométrica generada, antes de las separaciones adicionales por UV, materiales o normales que puede realizar un exportador o Unity.

| Variante | Voxel (m) | Ancho × fondo × alto (m) | Piezas | Vértices | Triángulos | X en galería (m) |
| --- | --- | --- | --- | --- | --- | --- |
| 01_Ligera | 0.065 | 1.495 × 1.495 × 3.77 | 33 | 962 | 1410 | -4.8 |
| 02_Actual | 0.07 | 1.89 × 1.89 × 4.41 | 33 | 1680 | 2664 | -1.6 |
| 03_Expedicion | 0.07 | 2.17 × 2.17 × 4.83 | 33 | 2223 | 3534 | 1.6 |
| 04_Robusta | 0.075 | 2.625 × 2.625 × 5.775 | 35 | 4072 | 6630 | 5.0 |

- **Ligera:** sección cuadrada, terrazas anchas en la punta, marfil, detalles naranja y cian. Fuselaje de aproximadamente 0,715 m de ancho.
- **Actual:** sección cuadrada con esquinas recortadas, punta de escalones grandes y gris claro azulado. Fuselaje de aproximadamente 1,05 m. Es la elegida para jugar.
- **Expedición:** sección circular rasterizada, más capacidad y refuerzos discretos. Fuselaje de aproximadamente 1,19 m; acero oscuro.
- **Robusta:** cuerpo más ancho, blindajes longitudinales, aletas más gruesas y cuatro propulsores laterales compactos en el tercio inferior. Cuerpo nominal cercano a 1,575 m, más los refuerzos; antracita y acentos apagados.

Las aletas ligeras tienen un voxel de espesor; en la robusta se utilizan tres voxels. Las secciones curvas siguen siendo escalones de cubos: no se añadió Subdivision Surface ni suavizado de normales al modelo.

La comprobación comparativa registró luminancias lineales de textura aproximadamente **0,703 → 0,376 → 0,128 → 0,026**, confirmando la progresión de claro a oscuro. Estos valores corresponden al muestreo de la textura del casco, no a una medición fotométrica de los renders iluminados.

![Galería de variantes, de ligera a robusta](../CoheteVoxel/variantes/renders/isometrica.png)

<a id="archivos"></a>

## 6. Organización de archivos y entregables

```text
LABB_IDSE/
├── Cohete.blend / Cohete.blend1 / Cohete.fbx     Referencias anteriores
├── CoheteVoxel/
│   ├── CoheteVoxel.blend                       Galería actual de cuatro modelos
│   ├── CoheteVoxel.fbx / CoheteVoxel.glb         Solo la segunda variante
│   ├── config.json / family_styles.json
│   ├── geometry_report.json / validation_report.json
│   ├── scripts/                               Generación, exportación e instalación
│   ├── tests/                                 Auditorías y regresiones
│   ├── textures/                               Atlas de la segunda variante
│   ├── renders/                                Presentación histórica del esbelto oscuro
│   ├── reference/                              Imagen de Cohete.blend1
│   ├── variantes/
│   │   ├── 01_Ligera/ 02_Actual/ 03_Expedicion/ 04_Robusta/
│   │   ├── CoheteVoxel_Variantes.blend
│   │   ├── manifest.json / comparison_validation.json
│   │   └── renders/                            Galería isométrica/frontal/superior
│   ├── FlightPreview/                          Modelo individual, imagen y verificaciones
│   ├── unity/                                  Fuentes de los dos importadores iniciales
│   ├── versions/v1/ y versions/family_v3/
│   └── *-backup/                               Copias de fases de integración y física
└── my-project/
    ├── Assets/
    │   ├── Escenas/SampleScene.unity
    │   ├── Scripts/                            Código de ejecución C#
    │   ├── Formas/Cohete 1.fbx                   Modelo original conservado
    │   ├── Sonidos/                             Audio existente
    │   └── CoheteVoxel/
    │       ├── CoheteVoxel.fbx / CoheteVoxel.prefab
    │       ├── Materials/ Textures/ Editor/
    │       ├── Variants/                        FBX, atlas, materiales y prefabs
    │       └── Flight/
    │           ├── CoheteJugador.prefab
    │           ├── CoheteFlight.inputactions
    │           ├── CollisionMeshes/RocketUnitHull.asset
    │           ├── reportes y marcadores de configuración
    │           └── documentación específica
    ├── ProjectSettings/ Packages/
    ├── Temp/rocket-steering-state.json           Diagnóstico transitorio de Play Mode
    └── INFORME_TECNICO_COMPLETO_COHETE_VOXEL.md
```

Cada carpeta numerada de variante conserva `.blend`, `.fbx`, `.glb`, `config.json`, atlas y reportes. El `.blend` individual de la segunda variante está en `../CoheteVoxel/variantes/02_Actual/CoheteVoxel.blend`; el `.blend` principal de CoheteVoxel muestra la galería completa.

Para generar nuevos modelos se necesita conservar también la carpeta `CoheteVoxel`, un nivel antes del proyecto. El juego ya importado usa los recursos de `Assets`; su ejecución no depende de abrir Blender ni de leer los scripts externos.

<a id="generacion"></a>

## 7. Generación procedural de geometría en Blender

## 7.1. Representación de la ocupación

La construcción usa un diccionario de celdas enteras:

```python
cells[(x, y, z)] = (owner, color_index, material_index)
```

`owner` identifica una pieza, por ejemplo `01_Fuselage` o `20_Fin_Left`. Cada coordenada tiene un único propietario; una asignación posterior reemplaza la anterior. Esto elimina interpenetraciones de sólidos de distintos cubos, pero también hace importante el orden de construcción. La protección de aletas frente a detalles posteriores surgió precisamente de esta prioridad.

Las coordenadas del generador usan Z como altura y −Y como frente. La escala física se aplica con `voxel_size`. En la variante elegida, una unidad de la cuadrícula equivale a **0,07 m**.

## 7.2. Funciones y perfiles

| Función | Papel |
| --- | --- |
| `put` | Asigna una celda, propietario, color y material |
| `box` | Rellena intervalos cúbicos semiabiertos en la construcción base |
| `section` | Decide si una coordenada pertenece a la sección de un nivel |
| `column` | Apila secciones para fuselaje, cabina, motores y punta |
| `variant_shapes.build(cfg)` | Construye la ocupación completa y los pivotes de la variante |
| `reparent` | Cambia de padre preservando la matriz mundial |
| `srgb_to_linear` | Convierte los valores de paleta antes de escribir los píxeles |

La variante ligera usa `max(abs(x), abs(y))` para un contorno cuadrado. La segunda usa un cuadrado con esquinas recortadas mediante una condición adicional sobre `abs(x)+abs(y)`. Expedición y robusta emplean una prueba circular `x*x + y*y <= (r+0.5)**2`, rasterizada sobre celdas enteras.

La punta ligera y la segunda utilizan terrazas discretas de dos capas. Las mayores muestrean un perfil basado en coseno y exponentes para aproximar una ojiva con escalones. Las alturas de cabina, nariz, punta, antena, alcance de aletas y tamaño/posición de motores están en `PROFILES` de `variant_shapes.py`.

`generate.py` conserva un bloque base histórico. Cuando `config.json` contiene `variant: actual`, `ligera`, `expedicion` o `robusta`, ese bloque se sustituye por el resultado de `variant_shapes.build` antes de mallar. **Para modificar la familia actual, la fuente geométrica principal es `variant_shapes.py`.**

## 7.3. Optimización

Para cada celda se revisan sus seis vecinos. Si el vecino pertenece al mismo objeto, la cara compartida no se genera. Si pertenece a otro objeto, se conserva una tapa para que ambas piezas queden cerradas al separarse en una animación.

Las caras restantes se agrupan por propietario, eje, sentido, plano, color y material. El algoritmo greedy encuentra rectángulos contiguos y los convierte en un solo quad. Después se sueldan vértices coincidentes dentro de cada objeto.

Para la variante elegida, el reporte actual registra:

| Métrica | Valor |
| --- | ---: |
| Voxels ocupados | 8.901 |
| Caras internas de voxel omitidas | 47.392 |
| Caras de interfaz entre piezas conservadas antes de fusionar | 1.752 |
| Vértices geométricos finales | 1.680 |
| Quads finales | 1.332 |
| Triángulos equivalentes | 2.664 |

El conteo de caras internas cuenta caras orientadas de los voxels; no equivale a ese mismo número de triángulos finales. Las tapas entre piezas son intencionales. Las mallas pueden contener vértices en T debido al mallado greedy, por lo que se destinan a props rígidos de videojuego, no a subdivisión o impresión 3D.

La partición greedy puede producir distinto número de triángulos en dos piezas reflejadas y aun así conservar exactamente la misma ocupación y forma. La simetría se verifica con voxels, dimensiones y posiciones, no exigiendo que cada triangulación sea idéntica.

<a id="componentes"></a>

## 8. Componentes, pivotes y preparación para animación

La raíz de Blender agrupa las piezas y no cuenta como malla. La variante elegida conserva los siguientes componentes:

| Objeto | Vértices | Quads | Triángulos |
| --- | --- | --- | --- |
| 01_Fuselage | 456 | 376 | 752 |
| 02_Cabin | 132 | 94 | 188 |
| 03_Window_Front | 20 | 14 | 28 |
| 03_Window_Left | 20 | 14 | 28 |
| 03_Window_Rear | 20 | 14 | 28 |
| 03_Window_Right | 20 | 14 | 28 |
| 04_Nose | 236 | 178 | 356 |
| 05_Antenna | 12 | 10 | 20 |
| 10_Booster_FL | 8 | 6 | 12 |
| 10_Booster_FR | 8 | 6 | 12 |
| 10_Booster_RL | 8 | 6 | 12 |
| 10_Booster_RR | 8 | 6 | 12 |
| 11_Nozzle_FL | 84 | 78 | 156 |
| 11_Nozzle_FR | 84 | 78 | 156 |
| 11_Nozzle_RL | 84 | 78 | 156 |
| 11_Nozzle_RR | 84 | 78 | 156 |
| 12_Core_FL | 8 | 6 | 12 |
| 12_Core_FR | 8 | 6 | 12 |
| 12_Core_RL | 8 | 6 | 12 |
| 12_Core_RR | 8 | 6 | 12 |
| 20_Fin_Front | 56 | 38 | 76 |
| 20_Fin_Left | 56 | 38 | 76 |
| 20_Fin_Rear | 52 | 36 | 72 |
| 20_Fin_Right | 52 | 36 | 72 |
| 21_Hinge_Front | 16 | 12 | 24 |
| 21_Hinge_Left | 16 | 12 | 24 |
| 21_Hinge_Rear | 16 | 12 | 24 |
| 21_Hinge_Right | 16 | 12 | 24 |
| 30_ServicePanel | 36 | 26 | 52 |
| 31_Vents | 16 | 12 | 24 |
| 32_Latch | 8 | 6 | 12 |
| 33_RearSpine | 16 | 12 | 24 |
| 34_RearClips | 8 | 6 | 12 |

- Cada `10_Booster_*` lleva su `11_Nozzle_*` y `12_Core_*` como hijos.
- Las cuatro ventanas dependen de `02_Cabin`.
- La antena depende de `04_Nose`.
- Las aletas tienen pivotes cerca de la unión al cuerpo.
- Paneles, rejillas, pestillo, conducto y clips permanecen como piezas independientes.

La robusta incorpora además soportes `06_Braces` y refuerzos `35_ArmorRails`. La independencia permite animaciones rígidas futuras o cambios de estado por pieza. No se crearon armature, skinning, Animator Controller ni clips de animación pregrabados.

La geometría del juego se mueve como un conjunto rígido bajo `Nave`. No se añadió un Rigidbody a cada pieza, lo que habría separado la nave en cuerpos físicos independientes.

<a id="materiales"></a>

## 9. Paletas, atlas pixelado y materiales

## 9.1. Paletas finales

Los valores de configuración son sRGB de 0 a 255. Se utilizan ocho roles de color:

| Rol | Ligera | Actual | Expedición | Robusta |
| --- | --- | --- | --- | --- |
| hull | #D7DCCF — (215, 220, 207) | #97A8AB — (151, 168, 171) | #586671 — (88, 102, 113) | #262D36 — (38, 45, 54) |
| copper | #E18F3D — (225, 143, 61) | #B57541 — (181, 117, 65) | #835A3A — (131, 90, 58) | #5E4331 — (94, 67, 49) |
| graphite | #4C5B65 — (76, 91, 101) | #34424B — (52, 66, 75) | #1D2730 — (29, 39, 48) | #11161D — (17, 22, 29) |
| steel | #B3BEBA — (179, 190, 186) | #7D8F97 — (125, 143, 151) | #65747E — (101, 116, 126) | #424E59 — (66, 78, 89) |
| glass | #27647A — (39, 100, 122) | #18495E — (24, 73, 94) | #11303F — (17, 48, 63) | #0C202C — (12, 32, 44) |
| cyan | #57CAD8 — (87, 202, 216) | #41A9BD — (65, 169, 189) | #2B8193 — (43, 129, 147) | #216377 — (33, 99, 119) |
| marking | #F0F1DD — (240, 241, 221) | #D4DBD2 — (212, 219, 210) | #99A4A8 — (153, 164, 168) | #67747F — (103, 116, 127) |
| shadow | #A0ABAA — (160, 171, 170) | #697D86 — (105, 125, 134) | #3C4A55 — (60, 74, 85) | #1A2028 — (26, 32, 40) |

El atlas tiene **128 × 64 píxeles**, con distribución **4 × 2 de tiles de 32 × 32**. La semilla 42 produce variación de píxeles repetible y contenida. No se crean fotografías ni mapas de normales para simular el voxel.

## 9.2. Conversión de color y muestreo

Antes de escribir cada píxel se convierte sRGB a lineal:

```text
v = canal_sRGB / 255
lineal = v / 12,92                         si v <= 0,04045
lineal = ((v + 0,055) / 1,055) ^ 2,4       en otro caso
```

La conversión corrigió una primera versión que aparecía más clara de lo previsto. El atlas se guarda en PNG y se empaqueta en el `.blend`.

Los nodos de imagen usan `Closest` y extensión `EXTEND`. Las UV de cada quad permanecen dentro del tile correspondiente, con margen de 1,5 píxeles para reducir contaminación de colores vecinos. Cada cara fusionada usa un tile completo, de modo que la densidad de píxel puede variar según el tamaño del rectángulo; no se implementó una densidad texel mundial constante.

En Unity se utiliza **Filter Mode: Point**, sin mipmaps ni compresión, sRGB activado, Wrap Mode Clamp y Alpha Source None. El atlas es opaco. La imagen renderizada puede tener antialiasing de bordes aunque el muestreo de textura sea nearest; eso no añade superficies curvas al modelo.

En el GLB actual se verificó `magFilter=9728` —nearest—, `minFilter=9984` —nearest mipmap nearest— y Clamp to Edge. La configuración específica de Unity desactiva los mipmaps.

## 9.3. Materiales

| Material | Metallic | Roughness Blender | Smoothness Unity | Emisión |
| --- | ---: | ---: | ---: | --- |
| VX_Hull | 0,15 | 0,70 | 0,30 | Sin emisión |
| VX_Metal | 0,65 | 0,48 | 0,52 | Sin emisión |
| VX_Glass | 0,45 | 0,22 | 0,78 | Sin emisión |
| VX_Light | 0,15 | 0,35 | 0,65 | Color del atlas, intensidad 0,65 |

Las ventanas son cristales estilizados opacos, con reflejo y color oscuro/cian. No son ventanas transparentes con interior modelado.

El segundo modelo usa `Assets/CoheteVoxel/Materials`. Los demás usan `Assets/CoheteVoxel/Variants/Materials/<variante>`, con atlas propios. Esto evita que un remapeo global haga que las cuatro variantes adopten la misma paleta.

Los materiales del render y los de Unity comparten intención PBR, pero una escena URP con otras luces o exposición no reproduce exactamente el estudio de Cycles.

<a id="renders"></a>

## 10. Escenas de presentación, cámaras y renders de Blender

El generador separa la colección del cohete de la colección de presentación. El estudio contiene suelo, plataforma y tres luces de área: principal, relleno y contraluz. Las exportaciones seleccionan únicamente raíz y mallas del cohete.

| Configuración | Presentación individual | Galería |
| --- | --- | --- |
| Motor | Cycles CPU | Cycles CPU |
| Muestras | 48 por defecto | 48 |
| Denoising | Activado | Activado |
| Transformación de vista | AgX | AgX |
| Resolución | 1.000 × 1.000 | 1.800 × 1.100 |
| Cámaras | Frontal, lateral, superior e isométrica | Isométrica, frontal y superior |
| Tipo de cámara | Ortográfica | Ortográfica |
| Luz principal | 850 W, tamaño 4 a escala base | 4.200 W, tamaño 9 |
| Relleno | 550 W, tamaño 3 a escala base | 2.600 W, tamaño 8 |
| Contraluz | 1.150 W, tamaño 3 a escala base | 4.200 W, tamaño 7 |

La escala de encuadre del estudio individual se ajusta con el tamaño del voxel y las dimensiones del modelo. La galería coloca las variantes en X = −4,8; −1,6; 1,6 y 5,0 m, con bases y rótulos. Las bases miden aproximadamente 2,95 × 3,8 × 0,10 m.

### Correspondencia de imágenes

| Ruta | Contenido |
| --- | --- |
| `../CoheteVoxel/reference/Cohete_blend1.png` | Inspección de la referencia original, 900 × 900 |
| `../CoheteVoxel/versions/v1/renders/` | Presentación de la primera propuesta voluminosa |
| `../CoheteVoxel/renders/` | Cuatro vistas históricas del modelo esbelto oscuro anterior a la familia clara/oscura |
| `../CoheteVoxel/variantes/renders/` | Tres vistas comparativas de la familia con progresión de color |
| `../CoheteVoxel/FlightPreview/cohete_jugador.png` | Presentación individual elegida, renderizada en Blender |
| `FlightValidation/preview_unity.png` | Salida prevista de la suite de Play Mode si se ejecuta con render; no se encontró ese archivo como evidencia en esta revisión |

`--skip-render` conserva PNG anteriores: generar una malla nueva no actualiza automáticamente esas imágenes. La última corrección de propiedad de celdas conservó la envolvente exterior, pero las métricas actuales se obtienen de los reportes y no de la fecha de los PNG.

<a id="exportacion"></a>

## 11. Exportación FBX/GLB y conservación de Blender

La exportación FBX utiliza selección de objetos, tipos EMPTY/MESH, eje forward −Z, eje up Y, escala de unidades aplicada, normales de caras, ausencia de leaf bones y animación desactivada. Se solicita copia/inclusión de texturas. También se conserva el PNG externo para la importación explícita.

GLB se exporta como glTF binario, con conversión a Y-up, UV, normales, materiales PBR y textura embebida. El proyecto Unity utiliza FBX; no se instaló un importador adicional de glTF.

El `.blend` conserva los objetos editables, la textura empaquetada, las cámaras, las luces y la escena. No se modificaron los archivos originales de referencia.

### Validación de ida y vuelta

`validate.py` vuelve a importar FBX y GLB y comprueba:

1. Número y nombres de componentes.
2. Triángulos y dimensiones, con tolerancia de 1 mm para la envolvente.
3. UV existentes, coordenadas finitas y caras no degeneradas.
4. Volúmenes orientados positivos por objeto.
5. Materiales asignados a las caras.
6. Jerarquía de cada motor con tobera y núcleo.
7. Ausencia de cámara y luces en el modelo exportado.
8. Cabecera y tamaño del GLB, imágenes embebidas y sampler nearest de magnificación.

El reporte actual del elegido indica **PASS**, 33 objetos y 2.664 triángulos para ambos formatos. Los vértices que informa Unity pueden ser más que los 1.680 geométricos debido a las discontinuidades de normales planas, UV y materiales.

<a id="integracion"></a>

## 12. Integración en Unity y jerarquía jugable

La integración mantuvo el objeto original `Nave` y sus componentes de comportamiento. El modelo anterior quedó inactivo como respaldo; se insertó el nuevo conjunto visible como hijo y se adaptaron las colisiones. Se conservaron el AudioSource y la referencia al clip existente.

```text
Nave
├── Rigidbody                    Dinámico, gravedad y restricciones
├── NaveController               Entrada, motores, combustible, audio y reinicio
├── AudioSource                  Clip original del motor
├── modelo anterior              Inactivo
├── Visual_Cohete_Voxel
│   └── conjunto importado       33 mallas independientes
├── FlightColliders
│   ├── seis BoxColliders        Desactivados; plantillas de dimensiones
│   ├── Convex_Casco             MeshCollider Convex
│   ├── Convex_Hombro            MeshCollider Convex
│   ├── Convex_Nariz             MeshCollider Convex
│   ├── Convex_Aletas_X          MeshCollider Convex
│   ├── Convex_Aletas_Z          MeshCollider Convex
│   └── Convex_Base_Motores      MeshCollider Convex
└── EngineExhaust                 Creado al ejecutar
    ├── Jet_0 / Jet_1 / Jet_2 / Jet_3
    └── tres bloques por motor   MeshRenderer sin Collider ni Rigidbody
```

Solo existe un Rigidbody para la nave completa. Las partes visuales independientes no se simulan como cuerpos separados.

### Prefabs

- `Assets/CoheteVoxel/CoheteVoxel.prefab`: modelo visual de la segunda variante.
- `Assets/CoheteVoxel/Flight/CoheteJugador.prefab`: nave con comportamiento, audio y física.
- `Assets/CoheteVoxel/Variants/Ligera.prefab`, `Expedicion.prefab` y `Robusta.prefab`: variantes visuales.
- `Assets/CoheteVoxel/Variants/Cohetes_Comparacion.prefab`: cuatro opciones al costado.

La escena activa de juego mantiene una sola nave jugable. El prefab comparativo es un recurso de presentación y no un conjunto de cuatro jugadores del nivel.

La instalación conserva los `.meta` existentes. Los GUID permiten que texturas, modelos, scripts y materiales sigan enlazados al reemplazar contenido. Los fileID locales de un prefab pueden cambiar cuando Unity lo vuelve a serializar; por eso las herramientas comprueban referencias además de usar los nombres de los objetos.

<a id="fisica"></a>

## 13. Física del objeto principal: gravedad, masa e inercia

## 13.1. Rigidbody

| Propiedad | Configuración actual |
| --- | --- |
| Mass | 1,5 kg |
| Use Gravity | Activado |
| Is Kinematic | Desactivado |
| Linear Damping | 0,2 |
| Angular Damping | 0,6 |
| Interpolation | Interpolate |
| Collision Detection | Continuous Speculative |
| Velocidad angular máxima | 1,2 rad/s, aproximadamente 68,75°/s |
| Límite horizontal | ±12 m/s |
| Límite de ascenso | 16 m/s |
| Límite de caída | 20 m/s |
| Gravedad global | (0, −9,81, 0) m/s² |

`Awake` y `Reiniciar` aseguran gravedad activa y cuerpo dinámico, y despiertan el Rigidbody. La posición Y permanece libre en todos los estados. La detección continua especulativa se utiliza con los Mesh Colliders convexos.

El peso nominal es `m·g = 1,5·9,81 = 14,715 N`. El empuje colectivo máximo es 28 N, lo que deja una aceleración vertical ideal cercana a 8,86 m/s² antes de amortiguación. La masa no disminuye con el combustible: el medidor es una variable de juego.

## 13.2. Centro visual, pivote y centro de masa

Son conceptos diferentes:

- **Pivote del Transform:** origen de la jerarquía y de las coordenadas locales.
- **Centro visual:** centro de la envolvente geométrica, usado por la cámara.
- **Centro de masa:** punto de referencia de la dinámica de Rigidbody.
- **Centro de plataforma:** coordenada horizontal objetivo de lanzamiento.

La malla voxel original tiene un desplazamiento natural de medio voxel, aproximadamente `(0,035, 0,035)` en los ejes horizontales de Blender. `CentrarModeloVisual` y los configuradores de Editor miden la geometría importada y centran el conjunto en X/Z del objeto de juego. No dependen de asumir un signo fijo de conversión FBX.

La distribución física se obtiene de los seis volúmenes de colisión. Para cada volumen se calcula su volumen y su parte proporcional de la masa. El centro se fuerza sobre el eje X=Z=0 y la coordenada Y se pondera por volumen. Se aplican las inercias de caja y el teorema de ejes paralelos.

```text
Centro de masa local ≈ (0, 0,8018061, 0)
Inercia de referencia ≈ (1,4630613, 0,2694625, 1,4630613) kg·m²
Rotación de inercia = identidad
```

La igualdad de las inercias laterales corresponde a la simetría de los volúmenes. Es una aproximación basada en proxies de colisión, algunos solapados; no es una medición de la distribución real de metal, combustible y cabina de una nave física.

## 13.3. Qué hace la gravedad

La gravedad produce traslación descendente. Un campo gravitatorio uniforme no endereza por sí solo un cuerpo: una nave puede caer conservando inclinación o giro residual.

Con motores activos puede existir sustentación si la componente vertical del empuje compensa el peso. Estar usando gravedad no implica que deba caer aun con un empuje suficiente. La versión actual elimina el torque gratuito y el freno artificial; el resultado depende de fuerzas, contactos, inercia y Damping.

<a id="colliders"></a>

## 14. Mesh Collider Convex y colisiones compuestas

Cada hijo `Convex_*` contiene un MeshCollider con una malla asignada, `Convex=true`, `Is Trigger=false` y el componente activo. Las seis mallas forman una colisión compuesta que hereda el Rigidbody de `Nave`.

Convex obtiene una envolvente convexa de la malla para usarla como volumen de colisión dinámico. Una sola envolvente de toda la nave llenaría los espacios entre aletas y cuerpo. Se eligieron seis proxies simples, equivalentes a los volúmenes anteriores:

| Parte | Centro local aproximado | Tamaño local (m) |
| --- | --- | --- |
| Casco | (0; 0,80; 0) | 1,05 × 2,50 × 1,05 |
| Hombro | (0; 2,33; 0) | 0,75 × 0,56 × 0,75 |
| Nariz | (0; 2,80; 0) | 0,40 × 0,40 × 0,40 |
| Aletas X | (0; −0,28; 0) | 1,89 × 0,72 × 0,12 |
| Aletas Z | (0; −0,28; 0) | 0,12 × 0,72 × 1,89 |
| Base de motores | (0; −0,71; 0) | 0,77 × 0,28 × 0,77 |

Inicialmente se serializó la malla de cubo incorporada en Unity para que los colliders tuvieran geometría desde el comienzo. El configurador genera además `CollisionMeshes/RocketUnitHull.asset`: ocho vértices y 12 triángulos. Todos los colliders pueden compartir ese mismo mesh; sus Transforms aportan posición y escala.

Los Box Colliders originales se conservan **desactivados** como plantillas de edición. Activarlos junto con los Convex produciría contactos duplicados. `RocketConvexColliders.Ensure` comprueba/crea los hijos, configura las mallas y mantiene las plantillas desactivadas.

La asignación de malla se hace con el collider temporalmente desactivado; Convex se activa antes de reactivar el componente. Esto evita una configuración intermedia de malla no convexa en un cuerpo dinámico. Las mallas generadas de respaldo se liberan al destruir la nave; las mallas persistentes del proyecto no se destruyen.

### Cómo se configura en Inspector

1. Seleccionar `Nave/FlightColliders/Convex_Casco`.
2. Revisar el componente **Mesh Collider** y su campo **Mesh**.
3. Mantener **Convex** marcado e **Is Trigger** desmarcado.
4. Ajustar el Transform del proxy si se modifica la forma.
5. Mantener el Rigidbody en el padre `Nave`, compartido por las partes.

El menú `Tools > Cohete Voxel > Aplicar Convex Constraints y Damping` reconstruye/verifica esta configuración en escena y prefab.

<a id="constraints"></a>

## 15. Constraints y corredor vertical de lanzamiento

Hay dos estados de restricciones:

| Estado | Freeze Position X | Y | Z | Freeze Rotation X | Y | Z | Máscara |
| --- | --- | --- | --- | --- | --- | --- | ---: |
| Lanzamiento vertical | Sí | No | Sí | Sí | Sí | Sí | 122 |
| Vuelo lateral después de maniobrar | No | No | Sí | Sí | Sí | No | 56 |

La nave puede subir y bajar desde el inicio. El corredor vertical evita que pequeñas correcciones de contacto acumulen inclinación y desplazamiento lateral si el jugador nunca maniobra.

Mientras permanece bloqueada, se vuelve a alinear la posición X/Z con el origen inicial cuando el solver deja una desviación numérica. No se modifica Y para sostener la nave. La prueba nativa registra una desviación máxima del orden de micrómetros entre pasos físicos, descrita en los resultados; no se promete igualdad matemática infinita de todos los floats.

La transición al vuelo lateral requiere simultáneamente:

- ausencia de apoyo según el sondeo;
- empuje real mayor que el umbral;
- entrada de giro fuera de la zona muerta.

Una orden válida elimina la restricción Z de rotación y libera X. También se comprueban las restricciones reales del Rigidbody, se recalcula la inercia después del cambio y se despierta el cuerpo. Así se evita depender únicamente de una variable booleana que pudiera quedar desincronizada de las casillas de Rigidbody.

Soltar A/D no vuelve automáticamente al centro ni fuerza una orientación vertical después de haber maniobrado. **R** recupera la posición inicial, la orientación, el combustible y las restricciones de lanzamiento.

<a id="damping"></a>

## 16. Damping, Drag y eliminación del giro artificial

El nombre correcto es **Damping**, amortiguación. En Unity 6, `Linear Damping` corresponde al nombre anterior Drag y `Angular Damping` al anterior Angular Drag.

- `Linear Damping = 0,2` modera la velocidad lineal.
- `Angular Damping = 0,6` modera la velocidad de rotación.
- Los Constraints bloquean grados de libertad; Damping actúa sobre velocidades permitidas.
- Gravedad, empuje y contactos continúan actuando junto con la amortiguación.

El controlador anterior imponía una velocidad angular objetivo mediante un servo de torque, incluso sin potencia de motores. Esa parte fue sustituida por fuerzas aplicadas en las toberas. Después de soltar dirección ya no se aplica un counter-torque de control para imponer una pose; queda la inercia con la amortiguación y los contactos.

También se retiró la asignación fija de Damping dentro de `Awake`, que sobrescribía ajustes del Inspector. Los valores actuales se editan en el Rigidbody. El configurador de integración inicial puede aplicar valores predeterminados al reconfigurar toda la nave; el configurador específico de conceptos físicos conserva el Damping actual.

S/LT antes aplicaba una fuerza de frenado proporcional y opuesta a la velocidad. En la versión actual **reduce/corta el pedido de potencia**. Para frenar una trayectoria lateral se debe orientar la nave y utilizar empuje; no existe un freno vertical gratuito que contrarreste la gravedad.

<a id="motores"></a>

## 17. Propulsión colectiva y giro aéreo por motores

## 17.1. Entrada y rampa de potencia

El pedido de potencia es:

```text
pedido = entrada_de_empuje × (1 − entrada_S_o_LT)
```

La potencia real se aproxima gradualmente al pedido. `respuestaMotor = 0,18 s` limita la variación, lo que evita un encendido y apagado instantáneo de fuerza. El combustible limita la potencia disponible.

## 17.2. Posiciones de fuerza

Se buscan las mallas `11_Nozzle_FL/FR/RL/RR`. Sus centros geométricos se convierten al espacio local del Rigidbody. Si faltan, existe una disposición de respaldo de ±0,21 m en los ejes horizontales.

En la evidencia nativa las toberas están aproximadamente en:

```text
(+0,21; −0,71; +0,21)
(−0,21; −0,71; +0,21)
(+0,21; −0,71; −0,21)
(−0,21; −0,71; −0,21)
```

El signo real se toma de la posición y no del nombre FL/FR, ya que la conversión de coordenadas FBX puede invertir el sentido nominal de una etiqueta.

## 17.3. Reparto diferencial

Sean F=28 N, p la potencia real, d la dirección suavizada y δ=0,65:

```text
fracción_i = 0,25 × [1 − d × δ × signo(x_i)]
F_i = F × p × fracción_i
```

Con d=0 cada motor recibe un cuarto del empuje. Con d=1, los motores del lado X negativo aumentan y los del positivo disminuyen. La suma de fracciones sigue siendo 1: el giro conserva el empuje colectivo y el presupuesto de combustible.

La fuerza se aplica con:

```csharp
rb.AddForceAtPosition(direccionDelCuerpo * fuerzaMotor,
                     posicionFisicaDeLaTobera,
                     ForceMode.Force);
```

El momento resulta de la propia física:

```text
τ = Σ [(posición_motor − centro_de_masa) × fuerza_motor]
```

Con brazos de ±0,21 m y la configuración nominal, el momento máximo de giro es aproximadamente **3,822 N·m**. La distribución delante/detrás se conserva para cancelar momentos no deseados, y los ejes X/Y de rotación continúan restringidos para el juego lateral.

La potencia relativa visual puede llegar a 1,65 en un lado y 0,35 en el otro. Es una escala relativa a la potencia media nominal por motor, no una declaración de capacidad real certificada de motores.

## 17.4. Reglas de giro

A/D por sí solos no crean torque de control. Se necesita **estar en el aire y mantener empuje**. Sin combustible tampoco existe un giro nuevo comandado por los motores. La inercia de una maniobra previa puede continuar cuando ya no hay potencia; eso es movimiento físico residual, no una orden gratuita de giro.

`respuestaDireccion = 5` suaviza el cambio de reparto. `velocidadAngularMaxima = 1,2 rad/s` limita la simulación, pero no se asigna esa velocidad angular en cada paso. Las rotaciones del Transform solo se restablecen al inicializar o reiniciar.

Al aterrizar inclinado puede haber vuelco o apoyo diagonal por contacto físico. El controlador no endereza automáticamente la nave ni anula todos los momentos de colisión al tocar el suelo.

<a id="suelo"></a>

## 18. Detección de suelo y corrección específica del fallo A/D

## 18.1. Problema observado

El usuario indicó que la nave no giraba aun con Espacio+A/D en el aire. Una revisión nativa anterior también terminó con `No se libera el giro manual.`. Las pruebas matemáticas del reparto de fuerza no cubrían por sí solas toda la cadena suelo → restricciones → inercia → fuerzas.

Se identificó un riesgo en el uso de `Collider.bounds` con interpolación y en simulaciones manuales: los límites consultados podían representar una pose anterior. Además, el criterio del verificador necesitaba medir giro angular, no solo el desplazamiento del pivote, y la prueba debía inicializar explícitamente el foco.

No se aisló experimentalmente una única causa independiente de todas las demás. Se corrigió el conjunto de puntos de fallo y después se obtuvo un reporte nativo PASS con entrada, potencias y velocidad angular registradas.

## 18.2. Solución implementada

`CrearSondasSuelo` guarda la geometría de los colliders en coordenadas del cuerpo mediante la matriz relativa entre collider y raíz. Es una descripción local, independiente de la pose visual posterior.

`RocketGroundProbeMath.WorldBounds` reconstruye la envolvente a partir de:

```text
centro_mundial = posición_Rigidbody + R × (S × centro_local)
extensiones_mundiales = |R| × |S| × extensiones_locales
```

Se utilizan **`rb.position` y `rb.rotation`**, no la posición interpolada del renderer ni `Collider.bounds` para seguir el cuerpo.

Se busca el punto inferior de las formas y se lanzan hasta cinco rayos por forma cercana a ese nivel. El origen se eleva 0,04 m y el alcance añade el margen de suelo 0,06 m. Un impacto se acepta como apoyo si:

- no es un trigger;
- no pertenece al Rigidbody ni a la jerarquía de la propia nave;
- su normal tiene componente Y mayor que 0,55;
- pertenece a las capas configuradas.

Las consultas usan `RaycastNonAlloc` con un buffer reutilizado. Las paredes verticales no cuentan como suelo.

## 18.3. Desbloqueo y diagnóstico

Una orden de giro válida también revisa `rb.constraints`. Si Z sigue bloqueado, se aplica el modo de vuelo lateral, se recalcula la inercia y se despierta el cuerpo. El Inspector muestra entrada leída, reparto aplicado, restricciones y velocidad angular Z.

`RocketSteeringLiveDiagnostics` guarda el último intento A/D en `Temp/rocket-steering-state.json`, solo dentro del Editor y con frecuencia limitada. El diagnóstico registra la entrada efectiva, potencia, suelo, restricciones, inercia y cuatro puntos/potencias. Permite distinguir un fallo de entrada de un bloqueo de física.

Cinco regresiones específicas comprueban el contacto inicial, un cuerpo que ya ascendió aunque su representación visual anterior estuviera cerca del suelo, altura física, rotación y desplazamiento lateral de la sonda.

<a id="combustible"></a>

## 19. Combustible y estados del motor

| Parámetro | Valor |
| --- | ---: |
| Capacidad | 100 unidades |
| Consumo a potencia 1 | 15 unidades/s |
| Regeneración | 5 unidades/s |
| Respuesta de potencia | 0,18 s |
| Umbral de recuperación tras agotamiento | 10 % de capacidad |

`RocketFlightDynamics.StepMotor` trabaja con `dt`, limita entradas y combustible y aproxima la potencia gradualmente al pedido. El consumo es proporcional a la potencia real, no solo al estado del botón.

Cuando la cantidad disponible no alcanza para el paso, se limita la potencia. Al agotarse se pone la potencia a cero y se enclava el motor. Mantener el acelerador pulsado con el depósito vacío no permite regenerar combustible ni obtener impulsos gratuitos.

La regeneración ocurre cuando el pedido está liberado y la potencia ya cayó casi a cero. Después de recuperar al menos el 10 % con el acelerador liberado se puede volver a propulsar. A máxima potencia, la reserva nominal corresponde a unos 6,7 s de consumo continuo, con variación por la rampa y las maniobras.

**R** restaura combustible y elimina el enclavamiento. No existe un HUD de combustible nuevo en pantalla; el estado está disponible como `Fuel01` para futuras interfaces y se utiliza en las pruebas.

<a id="entradas"></a>

## 20. Entradas, foco, reinicio y controles finales

Se añadió `Assets/CoheteVoxel/Flight/CoheteFlight.inputactions`. Contiene dos mapas:

- **Flight:** Thrust, Steer, Brake y Reset.
- **Camera:** Zoom y Recenter.

La acción llamada internamente `Brake` conserva su identificador de compatibilidad, aunque su efecto actual es recortar la potencia.

| Acción | Teclado/ratón | Mando |
| --- | --- | --- |
| Empuje | Espacio, W o ↑ | RT o botón inferior A/Cruz |
| Dirección | A/D o ←/→ | Stick izquierdo |
| Reducción/corte de empuje | S o ↓ | LT |
| Reinicio | R | Start/Menu |
| Zoom | Rueda | Cruceta arriba/abajo |
| Restablecer cámara | C | Pulsar stick derecho |

La dirección requiere vuelo aéreo con potencia. En tierra los motores se mantienen equilibrados respecto de la orden A/D. Las teclas opuestas de un composite 1DAxis se compensan; el stick tiene deadzone de aproximadamente 0,12 a 0,95 y la maniobra exige superar además un umbral de intención de 0,08.

`RocketInputActions` crea una instancia propia del asset para cada consumidor. La nave habilita Flight y la cámara Camera. Deshabilitar una de ellas no desactiva el mapa de la otra. Si no se asigna el asset, existe una construcción de bindings de respaldo por código.

Al perder foco se limpian pedidos y potencia, se apagan efectos y audio. Al deshabilitar se liberan las Actions. No se usa un acceso directo a Keyboard como control principal; la lectura directa A/D del diagnóstico es solo para comparar hardware e InputAction en el Editor.

`Reiniciar` limpia pedidos, restaura masa dinámica/gravedad, posición y orientación iniciales, velocidades cero, combustible, corredor vertical y audio, despierta el Rigidbody y emite `Reiniciada` para recolocar la cámara.

<a id="camara"></a>

## 21. Cámara de juego y encuadre durante la inclinación

La cámara usa `CameraController` y sigue al objeto de juego conservado. El seguimiento sucede en `LateUpdate`, después de la actualización del cuerpo/representación del cuadro.

| Parámetro o mecanismo | Valor/comportamiento |
| --- | --- |
| Offset | (0; 2,5; −12) |
| Centro visual del modelo elegido | Aproximadamente (0; 1,355; 0), local al objetivo |
| Suavizado de posición | 0,18 s |
| Anticipación | Velocidad × 0,22 |
| Anticipación máxima | 2,5 m |
| Suavizado de anticipación | 0,35 s |
| Distancia de zoom | 8 a 22 m |
| Distancia inicial aproximada | 12,26 m |
| FOV | 58° a 63°, según velocidad |
| Salto grande | Recolocación directa si supera aproximadamente 30 m |
| R / C | Snap; C además restablece distancia |

El foco se calcula con `objetivo.TransformPoint(centroVisual)`. Esto hace que el centro de seguimiento corresponda a la nave inclinada, en vez de sumar un offset de centro fijo en coordenadas mundiales que se separaba del modelo al rotar.

La orientación de cámara se mantiene estable respecto del mundo; no hereda el roll del cohete. Suavizado y anticipación reducen temblores y muestran espacio en la dirección de movimiento. Se dispone de guardas ante objetivo ausente y pausa.

La cámara puede mantener al cohete cerca del centro de pantalla aun durante una caída; para distinguir seguimiento de ausencia de gravedad se observa el entorno o la velocidad Y en Inspector. No se implementaron Cinemachine ni colisiones de cámara con el escenario.

<a id="audiofx"></a>

## 22. Audio y efectos visuales de los cuatro motores

## 22.1. Audio conservado

Se reutiliza el clip que ya estaba en `Assets/Sonidos/freesound_community-jet-engine-startup-14537.mp3`, sin descargar otro audio durante el trabajo. El nombre del archivo no sustituye una revisión de licencia del recurso original.

Hay un AudioSource principal, sin reproducción automática. Al comenzar el empuje se reproduce la introducción; mientras continúa se repite el segmento configurado entre 2 y 5,8 s, limitado a la duración real del clip. Se aplican fade-in de 0,3 s y fade-out de 0,5 s, volumen relacionado con potencia y pitch aproximado entre 0,92 y 1,08.

Al perder foco, reiniciar o deshabilitar se detiene/limpia la reproducción. No se duplicó el mismo sonido en cuatro fuentes superpuestas.

## 22.2. Llamas voxel

`RocketThrusterEffects` crea cuatro emisores visuales y tres bloques por emisor: 12 renderers de efectos que comparten una malla simple y dos materiales. No añade colliders ni Rigidbody, por lo que los efectos no cambian la masa o los contactos.

Se intenta usar URP/Unlit, con respaldo URP/Lit. Los colores son cian/blanco y azul. La longitud, anchura y un pequeño parpadeo dependen de la potencia real de cada motor. Con empuje diferencial las dos parejas se ven distintas; sin potencia los emisores se desactivan.

Los bloques no proyectan sombras. Se actualizan Transforms, no se reconstruyen mallas por cuadro. Las mallas y materiales de ejecución se destruyen con la nave. No se implementó combustión volumétrica, iluminación física de la llama ni simulación de partículas.

<a id="arquitectura"></a>

## 23. Arquitectura C# y funciones de ejecución

## 23.1. NaveController

Es el coordinador de comportamiento del objeto principal.

| Función/API | Responsabilidad |
| --- | --- |
| `Awake` | Obtiene Rigidbody/AudioSource, asegura gravedad/cuerpo dinámico, centra modelo, configura restricciones y colisiones, masa/inercia, sondas, puntos de empuje, efectos y estado inicial |
| `OnEnable` | Clona el asset de entradas, localiza Actions y habilita Flight |
| `OnDisable` | Libera entradas y limpia potencia/audio/efectos |
| `OnDestroy` | Libera recursos de llamas y mallas convexas de respaldo |
| `LateUpdate` | Refleja las potencias en las llamas |
| `OnApplicationFocus` | Limpia entradas al perder foco |
| `LimpiarEntrada` | Pone pedidos, potencia y reparto a cero |
| `Update` | Lee InputActions, procesa R y actualiza audio |
| `FixedUpdate` | Sondeo, motor/combustible, permiso de giro, restricciones, corredor, cuatro fuerzas y límites de velocidad |
| `ConfigurarPuntosEmpuje` | Obtiene centros locales de las toberas o disposición de respaldo |
| `CrearSondasSuelo` | Convierte geometrías de collider en formas locales del cuerpo |
| `FormaSueloFisica` | Solicita la envolvente mundial calculada desde la pose del Rigidbody |
| `ActualizarSuelo` | Sondeos inferiores y filtros de soporte externo |
| `Reiniciar` | Restablece aparición, gravedad, combustible, velocidades y cámara mediante evento |
| `CentrarModeloVisual` | Centra el conjunto visual en X/Z conservando sus piezas y altura |
| `RecalcularMasaCentrada` | Calcula centro e inercias de los proxies activos, Box o Mesh |
| `ActualizarAudioPropulsion` | Introducción, bucle acotado, volumen, pitch y fades |
| `Fuel01`, `Throttle01`, `EnSuelo`, `PuedeGirar` | Estado normalizado y condiciones del control |
| `DireccionLeida`, `DireccionAplicada` | Diferencian entrada de orden ya suavizada/permitida |
| `PuntoEmpujeLocal`, `PotenciaMotor` | Exponen cada motor para Inspector y diagnóstico |
| `Body`, `TrayectoriaVerticalActiva`, `Reiniciada` | Acceso al cuerpo, estado de restricciones y notificación de reinicio |

El flujo de cada paso físico es:

```mermaid
flowchart TD
    A[Pose física y sondeo de suelo] --> B[Pedido colectivo y corte S/LT]
    B --> C[Rampa de motor y combustible]
    C --> D{Aire + potencia + dirección válida}
    D -->|Sí| E[Liberar X y giro Z; recalcular inercia]
    D -->|No| F[Mantener el estado de vuelo existente]
    E --> G[Suavizar reparto entre motores]
    F --> G
    G --> H[Aplicar cuatro AddForceAtPosition]
    H --> I[Limitar velocidad; Rigidbody integra fuerzas y contactos]
```

## 23.2. Clases auxiliares

| Clase | Funciones y cometido |
| --- | --- |
| `RocketFlightDynamics` | `StepMotor`: estado de combustible/potencia; `PoweredSteering`: permiso de giro; `EngineFraction`: reparto conservativo |
| `RocketGroundProbeMath` | `WorldBounds`: transforma formas locales desde la pose física, sin usar interpolación visual |
| `RocketConvexColliders` | `CreateHull`, `IsUnitHull`, `Ensure`, `ReleaseRuntimeMeshes`: mallas simples, asociación y ciclo de vida de colliders |
| `RocketInputActions` | Constructor con asset opcional y `Dispose`: aislamiento de mapas/bindings de cada consumidor |
| `RocketThrusterEffects` | Constructor, `MakeMaterial`, `Update`, `Dispose`: cuatro emisores de bloques sin física |
| `CameraController` | `OnEnable`, `OnDisable`, `Vincular`, `SetTarget`, `Snap`, `LateUpdate`: entradas de cámara, evento y seguimiento |

El código usa arrays y buffers reutilizados para potencia, puntos de fuerza y raycasts. El recálculo de masa puede crear arrays al iniciar o liberar restricciones; no se hace como un análisis completo de malla en cada cuadro.

<a id="editor"></a>

## 24. Herramientas de Editor, importación y automatización

Las herramientas siguientes están bajo `Assets/CoheteVoxel/Editor` y no forman parte del código de ejecución del jugador compilado.

| Archivo/clases | Funciones principales |
| --- | --- |
| `CoheteVoxelSetup.cs` — PixelImport / Setup | Importación Point, normales, escala; creación/remapeo URP y prefab visual del elegido |
| `CoheteVoxelVariantsSetup.cs` — VariantImport / VariantsSetup | Importación de variantes/atlas; carpetas y materiales individuales; layout y prefabs; revisión de paleta |
| `RocketFlightIntegration.cs` | Localiza Nave y cámara, conserva componentes, sustituye visual, configura colisiones/entradas/cámara, guarda escena y prefab; `LocalBounds`; entrada batch |
| `RocketPhysicsConceptsSetup.cs` | Genera `RocketUnitHull.asset`, configura Convex, conserva Damping y persiste escena/prefab |
| `RocketPoweredFlightSetup.cs` | Asegura gravedad/cuerpo dinámico, fija aparición cerca de plataforma, actualiza cámara y prefab |
| `RocketVerticalBalance.cs` | Auditoría de geometría/mirrors, centrado, masa, simulación de 60 ciclos y prueba de giro/reset |
| `RocketFlightValidation.cs` | Suite opcional en Play Mode con Keyboard/Gamepad sintéticos y captura de cámara |
| `NaveControllerInspector.cs` | Inspector con suelo, permiso, entrada, reparto, restricciones, velocidad y potencias en vivo |
| `RocketSteeringLiveDiagnostics.cs` | Último intento de giro en JSON dentro de Temp, con frecuencia limitada |

### Menús disponibles

```text
Tools > Cohete Voxel > Preparar materiales y prefab
Tools > Cohete Voxel > Preparar variantes al costado
Tools > Cohete Voxel > Integrar cohete jugable y controles
Tools > Cohete Voxel > Aplicar Convex Constraints y Damping
Tools > Cohete Voxel > Aplicar giro aereo por motores
Tools > Cohete Voxel > Verificar equilibrio y 60 despegues verticales
Tools > Cohete Voxel > Validar vuelo en Play Mode
```

### Marcadores y revisiones

Los archivos `*_requested.txt`, `*_applied.txt`, `integrate.txt` y las revisiones de paleta permiten aplicar configuraciones una vez y detectar cambios. Los callbacks `OnPostprocessAllAssets` y los inicializadores difieren el trabajo con `EditorApplication.delayCall` cuando hay compilación, importación o Play Mode.

Los prefabs y materiales existentes se conservan cuando así lo indica el configurador; se actualizan las referencias de textura/remapeo cuando cambia la paleta. Esta política evita sobrescribir indiscriminadamente ajustes del usuario. Algunos menús de integración sí reconfiguran la escena y sus valores predeterminados; por eso se conservan copias previas.

Los scripts externos `install_unity.py` e `install_variants_unity.py` instalan modelos, atlas e importadores iniciales. Los configuradores y controladores actuales dentro del proyecto Unity son la fuente del comportamiento; reinstalar solamente modelos no reconstruye desde cero todos los scripts de juego.

<a id="pruebas"></a>

## 25. Pruebas realizadas y resultados actuales

## 25.1. Capas de verificación

| Capa | Herramienta/evidencia | Resultado leído |
| --- | --- | --- |
| Exportación | `validation_report.json` del elegido y de variantes | PASS |
| Comparación | `comparison_validation.json` | Misma escala, suelo común, sin solapamientos y paletas independientes |
| Simetría procedural | `geometric_balance_report.json` | Cero voxels sin reflejo en X y profundidad; 14 pares |
| Malla guardada | `saved_mesh_balance_report.json` | 18 pares; cabina, punta y antena centradas |
| Compilación | `FlightPreview/compile.log` | exit_code=0 |
| Motor/combustible/reparto | `motor_checks.log` | 20 PASS |
| Sondas desde pose física | `ground_probe_checks.log` | Cinco PASS |
| Referencias de escena/prefab | `static_validation.json` | PASS |
| Conceptos físicos | `physics_concepts_validation.json` y reporte nativo de conceptos | PASS |
| Reglas de vuelo | `powered_flight_static_validation.json` | PASS |
| Física nativa | `Assets/CoheteVoxel/Flight/balance_report.json` | PASS, revisión vertical-balance-4-steering |
| Estado real en Play Mode | `Temp/rocket-steering-state.json` | Entrada efectiva, reparto y velocidad angular registrados |
| Suite de eventos sintéticos completa | `FlightValidation/playmode_report.json` | No encontrada; no se declara aprobada |

## 25.2. Las 20 comprobaciones de lógica

1. gradual startup
2. full throttle consumes fuel
3. empty fuel locks engine with no pulses
4. holding throttle cannot regenerate fuel
5. release regenerates and unlocks at ten percent
6. restart after regeneration
7. regeneration never exceeds capacity
8. equivalent motor behavior at 50 and 100 Hz
9. zero timestep does not consume fuel
10. input and fuel stay bounded
11. ground contact blocks right differential thrust
12. ground contact blocks left differential thrust
13. airborne steering requires engine power
14. stick noise does not turn rocket
15. right input works only with airborne thrust
16. left input works only with airborne thrust
17. equal engines give centered force and zero torque
18. right turn follows real clockwise differential moment
19. left and right engine moments are symmetric
20. differential steering conserves total thrust and fuel budget

## 25.3. Las cinco regresiones de sondeo

1. physical feet start near platform
2. airborne probe follows Rigidbody instead of stale launch renderer
3. stale grounded state cannot block steering at altitude
4. probe uses actual body rotation
5. probe tracks lateral physical pose

Las regresiones de sondeo ejecutan la función de producción contra los tipos de valor administrados de Unity. Verifican las matemáticas del detector, no sustituyen un mundo de contactos PhysX. Los tests de combustible llaman a la lógica de producción, no a una reproducción independiente de sus fórmulas.

## 25.4. Cómo se ejecuta la prueba nativa de 60 ciclos

El verificador abre una escena aditiva de Editor con `EditorSceneManager.NewScene`. Suspende temporalmente cuerpos y colliders del mundo existente y crea una copia de la nave con una plataforma de prueba. Cambia temporalmente la simulación a Script y ejecuta `FixedUpdate` más `PhysicsScene.Simulate`.

Las poses, velocidades, estados cinemáticos, colliders y modo de simulación se restauran en `finally`. No se deja simulando la nave real del nivel ni se conserva el mundo en modo Script al terminar.

Se usan distintas duraciones de empuje —0,25; 0,8; 1,6; 2,8; 0,4 y 1,2 s—, seguidas de intervalos de caída/aterrizaje. También se comprueban dirección en suelo, dirección sin motor en el aire, caída por gravedad, ruido pequeño de mando, giro con potencia y reset.

Los pedidos de esta prueba se inyectan en campos del controlador mediante reflexión. **Prueba la cadena de física del controlador, pero no valida por sí sola el recorrido de un evento real de teclado a través del Input System.** La suite de Play Mode independiente está implementada precisamente para esa otra capa.

<a id="resultados"></a>

## 26. Evidencia nativa final del equilibrio y del giro

| Medición | Resultado |
| --- | --- |
| Revisión | vertical-balance-4-steering |
| Estado | PASS |
| Ciclos | 60 |
| Tiempo simulado (s) | 556.1201782226562 |
| Deriva máxima horizontal (m) | 1.6879055692697875e-05 |
| Deriva máxima horizontal (mm) | 0.016879055692697875 |
| Roll máximo sin maniobra (grados) | 0.0 |
| Giro bloqueado en suelo | True |
| Giro bloqueado en aire sin motor | True |
| Gravedad hace caer | True |
| Giro aéreo habilitado | True |
| Reset recupera corredor | True |
| Entrada de prueba | 1.0 |
| Potencia colectiva de prueba | 1.0 |
| Velocidad angular Z (rad/s) | -1.2000000476837158 |
| Restricciones durante giro | 56 |
| Momento solicitado Z (N·m) | -3.821998357772827 |
| Potencias relativas de motores | [0.3500000238418579, 1.649999976158142, 0.3500000238418579, 1.649999976158142] |

Los 556,12 s equivalen aproximadamente a **9 min 16 s de tiempo simulado**, no necesariamente de reloj. La deriva máxima de aproximadamente 0,000016879 m equivale a **0,016879 mm**, o unos **16,9 micrómetros**. Es una medida pequeña pero distinta de cero; por ello no se declara perfección matemática infinita del solver.

La prueba de maniobra registró:

- `grounded=false` y `verticalLock=false`;
- entrada y reparto aplicados iguales a 1;
- potencia colectiva 1;
- Constraints 56, con Z de rotación libre;
- potencias aproximadas 0,35 / 1,65 / 0,35 / 1,65;
- velocidad angular Z de aproximadamente −1,2 rad/s;
- momento solicitado cercano a −3,822 N·m.

La posición registrada durante esa maniobra pertenece a la escena de prueba, no a la ubicación de aparición del nivel. El reporte de inercia de la maniobra registra `(0, 0, 1,463...)` en un estado con rotaciones X/Y restringidas; la referencia geométrica sin esa lectura de restricciones es la diagonal positiva calculada antes del ensayo. El eje funcional comprobado en la maniobra es Z.

También existe un snapshot de Play Mode en `Temp/rocket-steering-state.json` con entrada efectiva 1, potencia 1, suelo falso, restricciones 56 y velocidad angular −1,2 rad/s. Su campo de lectura directa de teclado vale 0, por lo que ese snapshot confirma respuesta de la entrada efectiva y del cuerpo, pero no identifica de manera inequívoca una tecla física concreta. No se extrapola a una certificación completa de todos los dispositivos.

Los resultados actuales sustituyen los reportes históricos fallidos. Algunos resúmenes anteriores de FlightPreview aún contienen la palabra «pendiente» porque se generaron antes de que el Editor escribiera el último PASS; para resolver contradicciones se prioriza el reporte nativo con revisión y fecha más recientes.

<a id="errores"></a>

## 27. Errores, defectos, diagnósticos y correcciones

| Problema observado o limitación | Diagnóstico/decisión | Corrección aplicada y estado |
| --- | --- | --- |
| Primera nave demasiado gruesa y cargada | Proporciones y depósitos laterales alejados de la referencia | Versión esbelta basada en Cohete.blend1; después familia gradual |
| Puntas y secciones demasiado curvas en las primeras variantes | Sección circular también en los modelos pequeños | Ligera cuadrada y segunda con esquinas recortadas/terrazas anchas |
| Colores demasiado uniformes y oscuros en la familia | Paleta/materiales compartidos y ausencia de progresión | Cuatro paletas y atlas/materiales independientes |
| Paleta más clara que los RGB previstos | Escritura de imagen sin conversión adecuada de espacio de color | Conversión explícita sRGB a lineal antes de guardar |
| Segmentos separados en las esquinas de las primeras toberas | Condición de borde cuadrado sobre sección recortada | Construcción por diferencia entre secciones |
| Continuidad insuficiente entre escalones de tobera | Interior que cambiaba con el radio de cada fila | Canal interior constante y pared continua |
| Conducto trasero reemplazaba cuatro celdas de la raíz de una aleta | Prioridad de escritura del diccionario de voxels | Detalles posteriores respetan propietarios Fin/Hinge; auditoría exacta de reflejos |
| Offset de medio voxel o signo FBX producía descentrado visual | Diferencia entre origen de cuadrícula y coordenadas importadas | Centración del conjunto por dimensiones reales en Unity |
| Pequeña deriva al repetir despegues sin dirección | Grados de libertad libres y correcciones de contacto | Masa centrada, corredor vertical, anclaje X/Z entre pasos y tolerancias explícitas |
| Damping cambiado en Inspector era sobrescrito | Asignaciones fijas de Awake | Eliminadas; Rigidbody conserva los valores editados |
| Giro A/D sin propulsión o apoyado | Servo AddTorque independiente de motores | Sustituido por AddForceAtPosition; permiso de aire/potencia y reparto diferencial |
| Frenado que hacía la caída poco natural | Fuerza artificial contraria a toda la velocidad | S/LT recorta potencia; gravedad e inercia continúan |
| Nave parecía quedarse inclinada | Confusión entre orientación, seguimiento de cámara y traslación | Gravedad/cuerpo dinámico asegurados; sin enderezamiento artificial; velocidad visible en Inspector |
| A/D no respondía aun con Espacio en aire | Cadena suelo/restricciones/inercia no cubierta por pruebas matemáticas previas | Pose física para sondas, verificación de restricciones reales, recálculo de inercia y pruebas nativas ampliadas; última revisión PASS |
| Verificador usó SceneManager.CreateScene en edición | API permitida para ese caso solo en Play Mode | EditorSceneManager.NewScene y aislamiento/restauración temporal del mundo |
| Prueba inicial de corredor falló por deriva de ≈10,8 µm | Umbral muy estricto y correcciones de contacto | Anclaje entre pasos y tolerancia explícita de 0,1 mm; se conserva la medición real de 16,9 µm en el reporte final |
| Prueba antigua marcó No se libera el giro manual | Comprobación compuesta y diagnóstico insuficiente | Registro de suelo, entrada, potencia, restricciones, inercia, motores y velocidad angular; criterio directo de giro |
| Riesgo de prueba con foco no inicializado | Ejecución manual de controlador en Editor | Foco explícito y comprobación de potencia durante ciclos |
| Riesgo de dejar cuerpos suspendidos si fallaba una prueba | Mutaciones del mundo fuera de una restauración completa | Capturas de estado y restauración de cuerpos/colliders/modo dentro de finally |
| Segunda instancia de Unity no pudo abrir el mismo proyecto | Proyecto ya abierto | No se cerró la sesión del usuario; se preparó una copia de prueba |
| Copia batch no conectó al servicio de licencias | IPC/licenciamiento de esa instancia inaccesible | Pruebas locales de compilación y ejecución en el Editor existente mediante herramientas de importación |
| AddAction no aceptaba expectedControlType como parámetro nombrado | Firma de API instalada de Input System diferente | Retirado ese argumento en el constructor de respaldo; asset JSON conserva tipo esperado |
| Compilación importó DLL duplicadas | Referencias repetidas en Managed y Managed/UnityEngine | Referencias deduplicadas por nombre |
| Faltaba referencia netstandard al compilar contra Unity | Dependencia de las bibliotecas actuales | Añadida la fachada incluida en Unity/Mono |
| Default literal no soportado por mcs utilizado | Especificación C# 7.0 del compilador de comprobación | Uso de default(Scene) |
| APIs FindObjectsSortMode/FindFirstObjectByType obsoletas | Cambios en Unity instalado | Uso de sobrecargas nuevas/FindAnyObjectByType |
| Pillow no estaba instalado | Dependencia innecesaria para crear el atlas | Imagen generada con bpy, sin instalar paquetes |
| Herramientas X11 no pudieron acceder al display | Sesión gráfica no accesible desde el entorno de ejecución | Sin manipular la ventana; diagnóstico mediante archivos y herramientas de Editor |
| Aviso de whitespace en solución .slnx generada | Finales de línea CRLF de un archivo producido por Unity | Se revisaron Assets/código sin reformatear la solución generada |
| Renders o resúmenes antiguos parecían corresponder al estado actual | Regeneraciones con skip-render y reportes históricos | Se documentan procedencia, fechas/revisiones y fuente de evidencia vigente |

La corrección de A/D se verificó después de cambios en varias partes de la cadena. Sería incorrecto atribuir con certeza experimental todo el problema a una sola línea sin una prueba aislada adicional.

<a id="reproduccion"></a>

## 28. Reproducción del flujo completo

Los comandos siguientes asumen la estructura de carpetas indicada en este informe y las herramientas ya instaladas.

## 28.1. Modelos y exportaciones

Desde la carpeta de modelos:

```bash
cd /home/jcondorip/Desktop/UNSA/LABB_IDSE/CoheteVoxel
blender -b --factory-startup -t 8 --python scripts/generate_variants.py
blender -b --factory-startup -t 4 --python scripts/validate_comparison.py
blender -b --factory-startup -t 4 --python tests/audit_saved_model.py
python3 tests/audit_vertical_geometry.py
```

Para iterar sin volver a renderizar:

```bash
blender -b --factory-startup -t 8 --python scripts/generate_variants.py -- --skip-render
```

Los PNG anteriores permanecen en ese caso. Para una variante individual en otra carpeta:

```bash
blender -b --factory-startup --python scripts/generate.py -- \
  --config variantes/02_Actual/config.json --output /tmp/cohete-variante
blender -b --factory-startup --python scripts/validate.py -- --root /tmp/cohete-variante
```

Para la presentación individual del elegido:

```bash
blender -b --factory-startup -t 8 --python scripts/render_selected.py
```

## 28.2. Instalación de modelos en Unity

```bash
python3 scripts/install_unity.py ../my-project
python3 scripts/install_variants_unity.py ../my-project
```

Esto actualiza modelos, atlas e importadores iniciales conservando los `.meta`. En Unity, fuera de Play Mode:

1. Assets > Refresh.
2. Abrir o recargar SampleScene si se conserva una copia anterior en memoria.
3. Revisar los reportes de importación/configuración.
4. Usar los menús de Cohete Voxel si se desea reconfigurar explícitamente.
5. Ejecutar el juego y probar Espacio+A/D después del despegue.

## 28.3. Verificación de código y regresiones

```bash
python3 tests/run_flight_checks.py
```

El runner obtiene la versión de Unity del proyecto, compila los scripts contra sus DLL, ejecuta las 20 pruebas de motor y las cinco de sonda y revisa escena, prefab, geometría y conceptos físicos. Requiere las DLL de Input System de `Library/ScriptAssemblies`, que se generan al importar el proyecto con Unity.

Para pruebas nativas, usar el menú de 60 despegues o el de validación en Play Mode. La segunda suite entra y sale de Play Mode y puede crear `FlightValidation/playmode_report.json` y una captura, si hay dispositivo gráfico disponible. La ejecución interactiva no cierra el Editor.

## 28.4. Regeneración frente a edición manual

Regenerar sobrescribe modelos y la galería de destino. Los cambios manuales deben guardarse en otra copia o incorporarse a scripts/configuración. El generador de modelos no produce por sí solo toda la lógica C# actual: hay que conservar el proyecto Unity con sus fuentes.

`integrate_unity_scene.py` y `add_convex_collider_assets.py` fueron herramientas de bootstrap/migración serializada. El camino actual preferente de reconfiguración es el Editor, que conoce la jerarquía real, los assets y sus referencias.

<a id="modificacion"></a>

## 29. Cómo modificar el proyecto y comprobar cada concepto

| Cambio deseado | Fuente o lugar de edición |
| --- | --- |
| Color de cada variante | `../CoheteVoxel/family_styles.json` |
| Escala física | `voxel_size` y lista profiles del generador de familia |
| Forma, alturas, aletas, motores | `PROFILES` y `build` en variant_shapes.py |
| Calidad de render | samples/render_resolution en configuración y estudio del generador |
| Potencia y respuesta | NaveController en Inspector |
| Intensidad del giro por diferencia de motores | Diferencia Empuje y Respuesta Dirección |
| Límite de giro | Velocidad Angular Máxima |
| Margen de apoyo | Distancia Suelo y Capas Suelo |
| Amortiguación | Rigidbody > Linear/Angular Damping |
| Grados de libertad | Rigidbody > Constraints; el controlador cambia estados al volar |
| Reasignación de controles | CoheteFlight.inputactions |
| Encadre y seguimiento | CameraController de Main Camera |
| Mallas de colisión | Hijos Convex_* y plantillas desactivadas de FlightColliders |
| Audio | AudioSource y parámetros de bucle/fades en NaveController |

### Secuencia manual recomendada de comprobación

1. Iniciar sin dirección y comprobar la aparición centrada y apoyada/cerca de la plataforma.
2. Pulsar A/D sin propulsar en tierra: no debe crear giro comandado.
3. Despegar con Espacio; al superar el margen de apoyo, mantenerlo y pulsar D.
4. Observar entrada ≠0, suelo falso, restricciones 56, potencias distintas y giro Z.
5. Repetir con A para comprobar el sentido contrario.
6. Soltar el motor: la nave cae y puede conservar inclinación/inercia.
7. Pulsar S/LT con propulsión: comprobar reducción de potencia, no frenado mágico.
8. Agotar combustible, soltar y recuperar al menos 10 % antes de volver a encender.
9. Pulsar R: origen, orientación y combustible iniciales.
10. Revisar zoom, C, estabilidad de cámara y controles de mando.

Los cambios hechos en Inspector durante Play Mode normalmente se descartan al salir. Para conservar ajustes, realizarlos fuera de Play Mode en escena o prefab.

<a id="backups"></a>

## 30. Copias de seguridad, compatibilidad y conservación del trabajo

Se conservaron las referencias originales y se crearon las siguientes copias fuera de Assets:

| Carpeta | Contenido/fase |
| --- | --- |
| `../CoheteVoxel/versions/v1` | Primera propuesta voluminosa y sus fuentes/entregables |
| `../CoheteVoxel/versions/family_v3` | Familia oscura anterior a la progresión final de paletas |
| `../CoheteVoxel/unity-integration-backup` | Escena, scripts y entradas antes de la integración; incluye cambios ya existentes del usuario |
| `../CoheteVoxel/vertical-flight-backup` | Estado previo al ajuste de equilibrio/corredor |
| `../CoheteVoxel/physics-concepts-backup` | Estado previo a Convex y ajuste de Damping |
| `../CoheteVoxel/powered-flight-backup` | Estado previo al giro por fuerzas de motores |
| `../CoheteVoxel/steering-fix-backup` | Estado previo a corregir el bloqueo A/D |

También existen `.blend1` de seguridad generados por Blender. No se hizo un commit, merge ni publicación del proyecto como parte de esta implementación.

El archivo `DynamicsManager.asset` muestra una actualización de serialización de Unity —incluido un cambio de formato de matriz de capas y threading—; su gravedad sigue en −9,81 y su simulación normal en FixedUpdate. No se confunde esa migración de formato con un nuevo sistema de física desarrollado para el juego.

Las rutas externas de este informe son relativas a la carpeta del proyecto y requieren conservar la estructura LABB_IDSE/CoheteVoxel + LABB_IDSE/my-project para mantener todos los enlaces de fuentes y reportes.

<a id="limites"></a>

## 31. Límites del resultado y verificaciones que no se afirman

- La simulación nativa validó 60 ciclos y una maniobra con datos del controlador; no demuestra todos los aterrizajes posibles, todas las colisiones ni estabilidad matemática por tiempo infinito.
- El snapshot de Play Mode confirma una entrada efectiva con giro, pero no reemplaza una certificación integral de hardware de teclado/mando. No se encontró el reporte final de la suite completa de eventos sintéticos.
- No se encontró una captura generada por esa suite que pueda presentarse como render de Unity; las imágenes de presentación entregadas son de Blender.
- El juego conserva un plano de movimiento XY y restricciones de giro, no libertad de vuelo espacial de seis ejes.
- No hay modelo completo de aerodinámica, cambio de masa por combustible, gimbal de toberas, calentamiento, daño, explosión, misiones, puntuación o aterrizaje automático nuevos.
- No se creó HUD de combustible en pantalla, controles táctiles ni Animator con clips; sí hay estado accesible e Inspector de diagnóstico.
- Los contactos usan proxies convexos, no cada voxel como collider. Los huecos visuales no se reproducen todos como cavidades físicas.
- El atlas usa color pixelado y constantes PBR; no hay mapas pintados independientes de normal/roughness/metallic.
- La ausencia de mipmaps favorece el pixel nítido pero puede producir aliasing a distancia. No se realizó un benchmark final de GPU/CPU en un dispositivo de destino.
- La separación en 33 mallas y los efectos de 12 bloques conservan flexibilidad; no se afirma que todo se renderice en un único draw call.
- Las mallas greedy pueden tener vértices en T. Las tapas entre piezas son deliberadas para animación rígida.
- Algunos PNG y resúmenes reflejan revisiones anteriores porque se usó skip-render. Las cifras y el estado final de este informe se toman de los reportes vigentes indicados.

Estas limitaciones delimitan lo implementado y la evidencia. No invalidan las comprobaciones PASS registradas, pero evitan atribuir al prototipo características que no se construyeron o no se probaron.

<a id="anexo-python"></a>

## Anexo A. Inventario completo de scripts Python y comprobaciones

| Archivo | Responsabilidad | Funciones declaradas |
| --- | --- | --- |
| [add_convex_collider_assets.py](../CoheteVoxel/scripts/add_convex_collider_assets.py) | Bootstrap serializado de seis proxies Convex con cubo incorporado. | `vec`, `vec` |
| [generate.py](../CoheteVoxel/scripts/generate.py) | Construcción individual, atlas, mallado, escena, FBX/GLB y render. | `srgb_to_linear`, `put`, `box`, `section`, `column`, `reparent`, `relocate`, `plain_material`, `aim` |
| [generate_variants.py](../CoheteVoxel/scripts/generate_variants.py) | Cuatro modelos, validación y galería; sincroniza el elegido. | `linkstudio`, `mat`, `aim` |
| [install_unity.py](../CoheteVoxel/scripts/install_unity.py) | Instala FBX/atlas/importador del elegido. | Flujo principal de script/CLI |
| [install_variants_unity.py](../CoheteVoxel/scripts/install_variants_unity.py) | Instala variantes, atlas, layout y revisión de estilos. | Flujo principal de script/CLI |
| [integrate_unity_scene.py](../CoheteVoxel/scripts/integrate_unity_scene.py) | Bootstrap histórico de la jerarquía jugable conservando referencias. | `guid`, `vec` |
| [render_selected.py](../CoheteVoxel/scripts/render_selected.py) | Presentación individual de 02_Actual. | Flujo principal de script/CLI |
| [validate.py](../CoheteVoxel/scripts/validate.py) | Reimportación FBX/GLB y verificación de buffers/sampler. | Flujo principal de script/CLI |
| [validate_comparison.py](../CoheteVoxel/scripts/validate_comparison.py) | Escala, suelo, no solapamiento y paletas de galería. | Flujo principal de script/CLI |
| [variant_shapes.py](../CoheteVoxel/scripts/variant_shapes.py) | Perfiles y ocupación de cada variante. | `build`, `put`, `section`, `column` |
| [audit_saved_model.py](../CoheteVoxel/tests/audit_saved_model.py) | Simetría en el .blend guardado, 18 pares y ejes principales. | `bounds`, `check` |
| [audit_vertical_geometry.py](../CoheteVoxel/tests/audit_vertical_geometry.py) | Simetría voxel exacta, pares e inercias analíticas de proxies. | `check`, `vec` |
| [run_flight_checks.py](../CoheteVoxel/tests/run_flight_checks.py) | Compila C#, ejecuta pruebas y auditorías. | Flujo principal de script/CLI |
| [validate_physics_concepts.py](../CoheteVoxel/tests/validate_physics_concepts.py) | Convex, malla cerrada, Constraints, Damping y Rigidbody único. | Flujo principal de script/CLI |
| [validate_powered_flight.py](../CoheteVoxel/tests/validate_powered_flight.py) | Fuerzas de motores, gravedad, gating y ausencia de torque/freno artificiales. | Flujo principal de script/CLI |
| [validate_unity_integration.py](../CoheteVoxel/tests/validate_unity_integration.py) | Referencias, IDs, assets, acciones y jerarquía conservada. | Flujo principal de script/CLI |

Los programas C# de comprobación externos al juego son [FlightMotorChecks.cs](../CoheteVoxel/tests/FlightMotorChecks.cs) y [GroundProbeChecks.cs](../CoheteVoxel/tests/GroundProbeChecks.cs). El primero ejecuta 20 casos de la lógica de producción; el segundo prueba el cálculo de sondas con tipos de valor de Unity.

<a id="anexo-csharp"></a>

## Anexo B. Inventario C# y catálogo de funciones

Los hashes identifican la revisión de fuentes consultada; las líneas pueden cambiar al editar el proyecto. Los constructores de `RocketInputActions`, `RocketThrusterEffects` y los inicializadores estáticos de herramientas de Editor se describen en las secciones de arquitectura/automatización y completan este catálogo de métodos.

| Archivo | Ámbito | SHA-256, primeros 16 caracteres |
| --- | --- | --- |
| [CameraController.cs](Assets/Scripts/CameraController.cs) | Ejecución | d62942d0f6a143d0 |
| [NaveController.cs](Assets/Scripts/NaveController.cs) | Ejecución | c9c0c5c82992b0e2 |
| [RocketConvexColliders.cs](Assets/Scripts/RocketConvexColliders.cs) | Ejecución | fc02cd64d743c0d6 |
| [RocketFlightDynamics.cs](Assets/Scripts/RocketFlightDynamics.cs) | Ejecución | 97ffa2d4a88bcdd1 |
| [RocketGroundProbeMath.cs](Assets/Scripts/RocketGroundProbeMath.cs) | Ejecución | f1cf421da3c34432 |
| [RocketInputActions.cs](Assets/Scripts/RocketInputActions.cs) | Ejecución | bafaddd8a41b6a81 |
| [RocketThrusterEffects.cs](Assets/Scripts/RocketThrusterEffects.cs) | Ejecución | dedf5f7be9ec7202 |
| [CoheteVoxelSetup.cs](Assets/CoheteVoxel/Editor/CoheteVoxelSetup.cs) | Editor | 0a99e2006c8100a2 |
| [CoheteVoxelVariantsSetup.cs](Assets/CoheteVoxel/Editor/CoheteVoxelVariantsSetup.cs) | Editor | e05c903bc12d5ad1 |
| [NaveControllerInspector.cs](Assets/CoheteVoxel/Editor/NaveControllerInspector.cs) | Editor | c52c0e784d3a8111 |
| [RocketFlightIntegration.cs](Assets/CoheteVoxel/Editor/RocketFlightIntegration.cs) | Editor | 2a789176e1db2ce3 |
| [RocketFlightValidation.cs](Assets/CoheteVoxel/Editor/RocketFlightValidation.cs) | Editor | 4cf3ef0714295438 |
| [RocketPhysicsConceptsSetup.cs](Assets/CoheteVoxel/Editor/RocketPhysicsConceptsSetup.cs) | Editor | 21f41b64cf13a3ad |
| [RocketPoweredFlightSetup.cs](Assets/CoheteVoxel/Editor/RocketPoweredFlightSetup.cs) | Editor | 1783ef6ee9b83fed |
| [RocketSteeringLiveDiagnostics.cs](Assets/CoheteVoxel/Editor/RocketSteeringLiveDiagnostics.cs) | Editor | e82c3ffdf68efd23 |
| [RocketVerticalBalance.cs](Assets/CoheteVoxel/Editor/RocketVerticalBalance.cs) | Editor | bcf112ed916fd730 |

### CameraController.cs

[Código fuente](Assets/Scripts/CameraController.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 25 | `void OnEnable()` |
| 35 | `void OnDisable()` |
| 40 | `void Vincular()` |
| 47 | `public void SetTarget(Transform target)` |
| 48 | `public void Snap()` |
| 49 | `void LateUpdate()` |

### NaveController.cs

[Código fuente](Assets/Scripts/NaveController.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 45 | `public Vector3 PuntoEmpujeLocal(int index)` |
| 46 | `public float PotenciaMotor(int index)` |
| 66 | `void Awake()` |
| 92 | `void OnEnable()` |
| 100 | `void OnDisable()` |
| 106 | `void OnDestroy()` |
| 107 | `void LateUpdate()` |
| 108 | `void OnApplicationFocus(bool focused)` |
| 113 | `void LimpiarEntrada()` |
| 118 | `void Update()` |
| 130 | `void FixedUpdate()` |
| 171 | `private void ConfigurarPuntosEmpuje()` |
| 183 | `private void CrearSondasSuelo()` |
| 205 | `private Bounds FormaSueloFisica(int index)` |
| 209 | `private void ActualizarSuelo()` |
| 234 | `public void Reiniciar()` |
| 246 | `public void CentrarModeloVisual()` |
| 264 | `public void RecalcularMasaCentrada()` |
| 303 | `private void ActualizarAudioPropulsion()` |

### RocketConvexColliders.cs

[Código fuente](Assets/Scripts/RocketConvexColliders.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 11 | `public static Mesh CreateHull(Vector3 center, Vector3 size, string name)` |
| 24 | `public static bool IsUnitHull(Mesh mesh)` |
| 29 | `public static void Ensure(Transform ship, Mesh sharedHull=null)` |
| 52 | `public static void ReleaseRuntimeMeshes(Transform ship)` |

### RocketFlightDynamics.cs

[Código fuente](Assets/Scripts/RocketFlightDynamics.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 6 | `public static float PoweredSteering(float input, float throttle, bool grounded, float deadzone)` |
| 11 | `public static float EngineFraction(float steering, float localX, float imbalance)` |
| 17 | `public static void StepMotor(ref float fuel, ref float throttle, ref bool depleted,` |

### RocketGroundProbeMath.cs

[Código fuente](Assets/Scripts/RocketGroundProbeMath.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 6 | `public static Bounds WorldBounds(Bounds local, Vector3 scale, Vector3 position, Quaternion rotation)` |

### RocketInputActions.cs

[Código fuente](Assets/Scripts/RocketInputActions.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 31 | `public void Dispose()` |

### RocketThrusterEffects.cs

[Código fuente](Assets/Scripts/RocketThrusterEffects.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 34 | `static Material MakeMaterial(Shader shader,Color color)` |
| 41 | `public void Update(float[] power)` |
| 60 | `public void Dispose()` |

### CoheteVoxelSetup.cs

[Código fuente](Assets/CoheteVoxel/Editor/CoheteVoxelSetup.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 11 | `void OnPreprocessTexture()` |
| 22 | `void OnPreprocessModel()` |
| 42 | `static void AutoSetup()` |
| 49 | `public static void Build()` |

### CoheteVoxelVariantsSetup.cs

[Código fuente](Assets/CoheteVoxel/Editor/CoheteVoxelVariantsSetup.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 10 | `void OnPreprocessTexture()` |
| 19 | `void OnPreprocessModel()` |
| 28 | `static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] movedFrom)` |
| 44 | `internal static void Check()` |
| 52 | `static void EnsureFolder(string path)` |
| 59 | `public static void Build()` |

### NaveControllerInspector.cs

[Código fuente](Assets/CoheteVoxel/Editor/NaveControllerInspector.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 7 | `public override void OnInspectorGUI()` |

### RocketFlightIntegration.cs

[Código fuente](Assets/CoheteVoxel/Editor/RocketFlightIntegration.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 13 | `static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)` |
| 27 | `internal static void Auto()` |
| 36 | `public static void Integrate()` |
| 129 | `static void AddBox(GameObject owner, Vector3 center, Vector3 size)` |
| 130 | `public static Bounds LocalBounds(Transform root, Renderer[] renderers)` |
| 146 | `public static void RunBatch()` |

### RocketFlightValidation.cs

[Código fuente](Assets/CoheteVoxel/Editor/RocketFlightValidation.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 32 | `public static void RunInEditor()` |
| 40 | `static void Require(bool condition, string message)` |
| 45 | `static void Keys(params Key[] keys)` |
| 46 | `static void Pad(float thrust = 0, float steer = 0)` |
| 47 | `static void Advance(int next)` |
| 48 | `static void Tick()` |
| 130 | `static void Capture()` |
| 141 | `static void Finish(bool pass, string error)` |

### RocketPhysicsConceptsSetup.cs

[Código fuente](Assets/CoheteVoxel/Editor/RocketPhysicsConceptsSetup.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 12 | `static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] movedFrom)` |
| 25 | `internal static void Auto()` |
| 33 | `public static void Configure(NaveController ship)` |
| 47 | `public static void Apply()` |

### RocketPoweredFlightSetup.cs

[Código fuente](Assets/CoheteVoxel/Editor/RocketPoweredFlightSetup.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 12 | `static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] movedFrom)` |
| 25 | `internal static void Auto()` |
| 33 | `public static void Configure(NaveController ship,Collider platform=null)` |
| 48 | `public static void Apply()` |

### RocketSteeringLiveDiagnostics.cs

[Código fuente](Assets/CoheteVoxel/Editor/RocketSteeringLiveDiagnostics.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 26 | `static void Tick()` |

### RocketVerticalBalance.cs

[Código fuente](Assets/CoheteVoxel/Editor/RocketVerticalBalance.cs)

| Línea de la revisión | Firma de función |
| --- | --- |
| 14 | `static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)` |
| 45 | `internal static void Auto()` |
| 54 | `public static void FixAndValidate()` |
| 100 | `static void FixShip(NaveController ship, Report report)` |
| 140 | `static void CheckPair(NaveController ship, Renderer[] all, string nameA, string nameB, int axis, List<Pair> report)` |
| 151 | `static void SimulateVerticalCycles(NaveController original, Report report)` |

<a id="evidencias"></a>

## Anexo C. Índice de evidencias y fuentes del informe

| Contenido | Archivo |
| --- | --- |
| Configuración individual | [../CoheteVoxel/config.json](../CoheteVoxel/config.json) |
| Paletas | [../CoheteVoxel/family_styles.json](../CoheteVoxel/family_styles.json) |
| Manifiesto final | [../CoheteVoxel/variantes/manifest.json](../CoheteVoxel/variantes/manifest.json) |
| Métricas del elegido | [../CoheteVoxel/geometry_report.json](../CoheteVoxel/geometry_report.json) |
| FBX/GLB del elegido | [../CoheteVoxel/validation_report.json](../CoheteVoxel/validation_report.json) |
| Comparación | [../CoheteVoxel/variantes/comparison_validation.json](../CoheteVoxel/variantes/comparison_validation.json) |
| Simetría procedural | [../CoheteVoxel/FlightPreview/geometric_balance_report.json](../CoheteVoxel/FlightPreview/geometric_balance_report.json) |
| Malla Blender | [../CoheteVoxel/FlightPreview/saved_mesh_balance_report.json](../CoheteVoxel/FlightPreview/saved_mesh_balance_report.json) |
| Compilación | [../CoheteVoxel/FlightPreview/compile.log](../CoheteVoxel/FlightPreview/compile.log) |
| 20 casos | [../CoheteVoxel/FlightPreview/motor_checks.log](../CoheteVoxel/FlightPreview/motor_checks.log) |
| Cinco sondas | [../CoheteVoxel/FlightPreview/ground_probe_checks.log](../CoheteVoxel/FlightPreview/ground_probe_checks.log) |
| Referencias | [../CoheteVoxel/FlightPreview/static_validation.json](../CoheteVoxel/FlightPreview/static_validation.json) |
| Conceptos físicos estáticos | [../CoheteVoxel/FlightPreview/physics_concepts_validation.json](../CoheteVoxel/FlightPreview/physics_concepts_validation.json) |
| Vuelo estático | [../CoheteVoxel/FlightPreview/powered_flight_static_validation.json](../CoheteVoxel/FlightPreview/powered_flight_static_validation.json) |
| Importación principal nativa | [Assets/CoheteVoxel/import_validation.json](Assets/CoheteVoxel/import_validation.json) |
| Importación de familia | [Assets/CoheteVoxel/Variants/import_validation.json](Assets/CoheteVoxel/Variants/import_validation.json) |
| Conceptos físicos nativos | [Assets/CoheteVoxel/Flight/physics_concepts_report.json](Assets/CoheteVoxel/Flight/physics_concepts_report.json) |
| Integración | [Assets/CoheteVoxel/Flight/integration_report.json](Assets/CoheteVoxel/Flight/integration_report.json) |
| Aplicación del vuelo por motores | [Assets/CoheteVoxel/Flight/powered_flight_report.json](Assets/CoheteVoxel/Flight/powered_flight_report.json) |
| Balance y giro nativos vigentes | [Assets/CoheteVoxel/Flight/balance_report.json](Assets/CoheteVoxel/Flight/balance_report.json) |
| Diagnóstico transitorio | [Temp/rocket-steering-state.json](Temp/rocket-steering-state.json) |
| Guía de conceptos | [Assets/CoheteVoxel/Flight/CONCEPTOS_FISICA.md](Assets/CoheteVoxel/Flight/CONCEPTOS_FISICA.md) |
| Guía de propulsores | [Assets/CoheteVoxel/Flight/VUELO_POR_PROPULSORES.md](Assets/CoheteVoxel/Flight/VUELO_POR_PROPULSORES.md) |
| Guía jugable | [Assets/CoheteVoxel/Flight/README.md](Assets/CoheteVoxel/Flight/README.md) |

La documentación técnica de API se consultó también en los XML instalados junto a Unity, especialmente `UnityEngine.PhysicsModule.xml`. El informe se basa en archivos, fuentes y reportes locales; no incorpora un volcado completo del log del Editor.

Los archivos de Temp pueden desaparecer al limpiar el proyecto. Los reportes y resúmenes con nombres genéricos pueden sobrescribirse en futuras ejecuciones; para una entrega académica conviene conservar una copia del informe junto con los reportes de la revisión indicada.

<a id="glosario"></a>

## Anexo D. Glosario de conceptos utilizados

| Concepto | Uso en este proyecto |
| --- | --- |
| Voxel | Celda cúbica de ocupación; su exterior se convierte en superficie de malla. |
| Mallado greedy | Fusión de rectángulos coplanares para reducir caras. |
| Face culling interno | Omisión de caras compartidas por voxels de la misma pieza. |
| UV / atlas | Coordenadas y textura que agrupan los colores/detalles pixelados. |
| Nearest / Point | Muestreo sin interpolación bilineal entre píxeles. |
| sRGB / lineal | Espacios de color convertidos explícitamente para producir los tonos previstos. |
| PBR / URP | Materiales físicamente basados y pipeline de render usado por Unity. |
| Prefab / GUID / fileID | Recurso reutilizable, identificador de asset y referencia local de objeto. |
| Rigidbody | Cuerpo físico único de la nave. |
| Collider compuesto | Varios colliders hijos que pertenecen al mismo cuerpo. |
| Convex | Envolvente convexa usada por las mallas físicas dinámicas. |
| Constraints | Restricción de traslaciones y rotaciones en ejes seleccionados. |
| Damping / Drag | Amortiguación de velocidades; no reemplaza restricciones ni gravedad. |
| Centro de masa / tensor de inercia | Distribución idealizada que define traslación y respuesta al momento. |
| Momento o torque | Efecto rotacional de fuerzas aplicadas fuera del centro de masa. |
| AddForceAtPosition | API que aplica fuerza y produce el momento correspondiente al punto. |
| Empuje diferencial | Distinta fuerza por lado conservando el empuje colectivo. |
| FixedUpdate | Paso de control relacionado con la integración física. |
| LateUpdate / interpolación | Actualización y representación suavizada, diferenciadas de la pose física. |
| Deadzone | Umbral para ignorar ruido de stick o pequeñas entradas involuntarias. |
| RaycastNonAlloc | Consulta de soporte que reutiliza un buffer de impactos. |
| Regresión | Prueba que mantiene cubierto un fallo identificado previamente. |
| Snapshot de diagnóstico | Registro de estado puntual; no equivale a una prueba exhaustiva de hardware. |

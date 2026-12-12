# Overborne · Carguero modular

Especificación: [rediseño de la nave](redisenio_nave.md). Referencias: [los cinco GIF](ship/).

![Vista en Unity de los cinco tiers, de Outcast a Overborne](VistaPreviaNave.png)

## Configuración y arte

- `game/Assets/Overborne/Gameplay/Content/Nave/Catalogo.asset` contiene 25 definiciones: valores efectivos, costos, requisito de nivel previo, clave de desbloqueo opcional y prefabs. Los niveles actuales no dependen de la identidad tecnológica general. Para T4 y T5 se usan cristales alienígenas; por ahora no hay bloqueos narrativos.
- `Ship_Root.prefab` separa la física del exterior. `Exterior.prefab` conserva el casco, cabina asimétrica, rampa y patas; cinco anclajes reciben los módulos. Las categorías tienen directorios propios con mallas voxel de caras planas, atlas de desgaste de 12 × 12 y escala de 5 cm por vóxel. Usa la convención local **+X proa, +Y cubierta, −Z costado visible**; el prefab adapta esos ejes al controlador de vuelo.
- Para sustituir una pieza, importa la nueva malla como prefab y reasigna la referencia en el catálogo. Conserva el origen del anclaje y el componente `ShipModuleVisual` con sus puntos de emisión, retroceso o efectos. Las cajas de colisión se declaran en ese componente y forman un solo cuerpo con la nave. La regeneración del Playground lee el catálogo existente.
- El carguero pasa directamente del embarque a los mandos. La previsualización de **Comercio → Ingeniería** usa una cámara propia y un ensamblaje sin física.

## Sistemas reutilizados

- `NaveController` mantiene la única simulación de vuelo XY. El Reactor aplica `consumoBase / eficiencia × (1 + recargoBoost × intensidadBoost × (1 − ahorroBoost))`. El combustible se repone mediante cápsulas (**F**), recargas de ruta o un servicio comercial. **E** solicita atraque en una cubierta asignada; el mismo controlador frena, nivela y posa la nave.
- El carguero T1 consume **1,5 unidades/s** a plena propulsión sin boost: un tanque de 100 dura unos **67 s de empuje continuo**. El Capítulo I empieza con 90 unidades; los saltos estelares tienen su propio coste.
- `ResourceInventory` mantiene la carga cuando cambia la capacidad. Cada pila usa un espacio lógico; sus límites se editan en las definiciones de recurso. Una reducción de capacidad en el laboratorio conserva el exceso. `Gameplay/Content/Inventario/Mochilas.asset` configura dimensiones, costos y módulos voxel de la mochila.
- `CrewSession` y `ShipBoarding` gestionan exploración y pilotaje. La compuerta exterior del módulo Cargo instalado da acceso al baúl. **T** repara el casco desde los mandos con un kit del baúl o la mochila. El escudo absorbe los primeros 25 puntos de impacto y regenera 5 por segundo tras seis segundos sin daño; el blindaje mitiga el daño restante al casco.
- `ShipWeaponMount` aplica cadencia, alcance y daño en el plano de vuelo. `ShipTurret` gira los emisores de cada variante hacia el cursor y espera a que abra la compuerta si apunta bajo el casco. Los pivotes de `Recoil` deben contener sus emisores de `Muzzles` y usar **+X** como eje del cañón. `IShipDamageTarget` conecta el blanco del laboratorio y futuros receptores de combate espacial.
- `ShipSystems` guarda las mejoras y el descuento de materiales de la mochila en una misma instantánea antes de aplicarlos en memoria. El formato v3 añade el nivel de la pistola y la salud de la piloto. Los guardados v1/v2 mantienen la carga y empiezan con pistola T1 y salud completa; v2 conserva la mochila, salvo la carabina retirada. El Capítulo I usa `Application.persistentDataPath/chapter-one.json` (v4, con progreso narrativo). La ruta histórica conserva `overborne.json` y el Playground conserva `Playground/overborne.json`, gestionado desde F1.
- El comercio añade saldo en Credits, existencias y recompensas reclamadas a esa misma instantánea. El abastecimiento y la reparación comercial modifican el combustible y el casco hasta sus máximos actuales, sin añadir cápsulas ni kits al inventario.

## Validación

- **Overborne → Validar nave modular** verifica catálogo, inventario, disparo continuo, HUD, mantenimiento en vuelo y atraque en Play Mode. En Linux con sesión gráfica, ejecuta `GDK_BACKEND=x11 SDL_VIDEODRIVER=x11 Unity -batchmode -force-glcore -projectPath game -executeMethod ShipValidation.Run`; devuelve 0 o 1. **Overborne → Regenerar iconos de inventario** rasteriza los mismos modelos voxel que usan los objetos recogibles y requiere un dispositivo gráfico.
- `-batchmode -quit -projectPath game -executeMethod ShipValidation.RenderTiers` renderiza los cinco tiers con la cámara de previsualización. Requiere dispositivo gráfico; guarda las imágenes en `OVERBORNE_RENDER_DIR` o el directorio temporal del sistema.
- En **F1 → Nave modular**, compara los cinco tiers en la galería. Prueba una mezcla T4/T2/T3/T5/T1 con los botones de cada categoría. En el puesto comercial, verifica que girar o alternar la vista de mejoras no modifica la nave.
- En el **Hangar**, despega y vuelve al atraque a velocidad baja. Pulsa **E** y comprueba que el HUD y la cámara cambian al desembarcar. **F2** activa la telemetría de vuelo; el blanco orbital permite comparar pulsos T1 y T5.
- Las herramientas de desarrollo se compilan con `UNITY_EDITOR` o `DEVELOPMENT_BUILD`. El perfil de campaña excluye la escena del Playground.

## Alcance actual

El carguero y sus 25 módulos son assets voxel reemplazables. El [Capítulo I](../../game/Assets/Overborne/Chapter/ChapterI.md) usa el pulso del carguero para fracturar vetas y los mercaderes para instalar mejoras. El combate espacial contra naves con IA queda pendiente; el Playground mantiene su blanco de pruebas.

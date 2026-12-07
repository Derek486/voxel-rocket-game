# Overborne · Carguero modular

Especificación: [rediseño de la nave](redisenio_nave.md). Referencias: [los cinco GIF](ship/).

![Vista en Unity de los cinco tiers, de Outcast a Overborne](VistaPreviaNave.png)

## Configuración y arte

- `game/Assets/Overborne/Gameplay/Content/Nave/Catalogo.asset` contiene 25 definiciones: valores efectivos, costos, requisito de nivel previo, clave de desbloqueo opcional y prefabs. Los niveles actuales no dependen de la identidad tecnológica general. Para T4 y T5 se usan cristales alienígenas; por ahora no hay bloqueos narrativos.
- `Ship_Root.prefab` separa la física del exterior. `Exterior.prefab` conserva el casco, cabina asimétrica, rampa y patas; cinco anclajes reciben los módulos. Las categorías tienen directorios propios con mallas voxel de caras planas, atlas de desgaste de 12 × 12 y escala de 5 cm por vóxel. Usa la convención local **+X proa, +Y cubierta, −Z costado visible**; el prefab adapta esos ejes al controlador de vuelo.
- Para sustituir una pieza, importa la nueva malla como prefab y reasigna la referencia en el catálogo. Conserva el origen del anclaje y el componente `ShipModuleVisual` con sus puntos de emisión, retroceso o efectos. Las cajas de colisión se declaran en ese componente y forman un solo cuerpo con la nave. La regeneración del Playground lee el catálogo existente.
- El camarote usa un corte separado con mamparo posterior, mandos, taller, espacio personal, bodega y esclusa. Conserva la distribución y los objetos interactivos al sustituir los módulos interiores de reactor o carga. La previsualización de ingeniería usa una cámara propia y un ensamblaje sin física.

## Sistemas reutilizados

- `NaveController` mantiene la única simulación de vuelo XY; consume los valores efectivos de Propulsión. El Reactor aplica `consumoBase / eficiencia × (1 + recargoBoost × intensidadBoost × (1 − ahorroBoost))`. El combustible no se regenera al flotar; se repone mediante recargas de ruta, cápsulas almacenadas o el servicio de un comerciante local con la nave aterrizada.
- `ResourceInventory` mantiene la carga cuando cambia la capacidad. Cada pila usa un espacio lógico; sus límites y acciones se editan en las definiciones de objeto. Una reducción de capacidad en el laboratorio conserva el exceso. `Gameplay/Content/Inventario/Mochilas.asset` configura dimensiones, costos y módulos voxel de la mochila.
- `CrewSession` y `ShipBoarding` gestionan los modos a pie, pilotaje y camarote. El baúl usa la compuerta exterior del módulo Cargo instalado. Los impactos reducen el casco según el blindaje; los kits de reparación se usan desde el baúl. Reiniciar la ruta restablece la posición y las balizas sin modificar carga, integridad ni combustible.
- `ShipWeaponMount` aplica cadencia, alcance y daño con emisores de cada variante. Los disparos siguen la proa; `IShipDamageTarget` conecta el blanco del laboratorio y futuros receptores de combate espacial.
- `ShipSystems` guarda las mejoras y el saldo del baúl en una misma instantánea antes de aplicarlos en memoria. El formato v3 añade el nivel de la pistola y la salud de la piloto. Los guardados v1/v2 mantienen la carga y empiezan con pistola T1 y salud completa; v2 conserva la mochila, salvo la carabina retirada. El Capítulo I usa `Application.persistentDataPath/chapter-one.json` (v4, con progreso narrativo). La ruta histórica conserva `overborne.json` y el Playground conserva `Playground/overborne.json`, gestionado desde F1.
- El comercio añade saldo en Credits, existencias y recompensas reclamadas a esa misma instantánea. El abastecimiento y la reparación comercial modifican el combustible y el casco hasta sus máximos actuales, sin añadir cápsulas ni kits al inventario.

## Validación

- **Overborne → Validar nave modular** ejecuta comprobaciones de catálogo, inventario y nave en Play Mode. En modo batch, usa `-batchmode -nographics -projectPath game -executeMethod ShipValidation.Run` sin `-quit`; la prueba devuelve código 0 o 1. **Overborne → Regenerar iconos de inventario** rasteriza los mismos modelos voxel que usan los objetos recogibles y requiere un dispositivo gráfico.
- `-batchmode -quit -projectPath game -executeMethod ShipValidation.RenderTiers` renderiza los cinco tiers con la cámara de ingeniería. Requiere dispositivo gráfico; guarda las imágenes en `OVERBORNE_RENDER_DIR` o el directorio temporal del sistema.
- En **F1 → Nave modular**, compara visualmente los cinco tiers en la galería. Prueba una mezcla T4/T2/T3/T5/T1 con los botones de cada categoría. En Ingeniería, confirma que girar o alternar la vista no modifica la nave.
- En **Hangar**, compara velocidad, aceleración y consumo con el mismo trayecto. En **F2**, verifica que soltar el mando en diagonal conserva la dirección de la inercia mientras la proa vuelve a horizontal. En el blanco orbital, compara el pulso T1 con T5. En tierra, usa **Impacto 25**, repara desde la bodega y comprueba que guardar/cargar reconstruye el estado.
- Las herramientas de desarrollo se compilan con `UNITY_EDITOR` o `DEVELOPMENT_BUILD`. El perfil de campaña excluye la escena del Playground.

## Alcance actual

El carguero y sus 25 módulos son assets voxel reemplazables. El [Capítulo I](../../game/Assets/Overborne/Chapter/ChapterI.md) reutiliza el pulso del carguero para fracturar vetas, deja las mejoras en Ingeniería y usa la misma simulación de vuelo para el atraque. El combate espacial contra naves con IA queda pendiente; el Playground mantiene su blanco de pruebas.

# Overborne · Carguero modular

Especificación: [rediseño de la nave](redisenio_nave.md). Referencias: [los cinco GIF](ship/).

![Vista en Unity de los cinco tiers, de Outcast a Overborne](VistaPreviaNave.png)

## Configuración y arte

- `game/Assets/Overborne/Gameplay/Content/Nave/Catalogo.asset` contiene 25 definiciones: valores efectivos, costos, requisito de nivel previo, clave de desbloqueo opcional y prefabs. Los niveles actuales no dependen de la identidad tecnológica general. Para T4 y T5 se usan cristales alienígenas; por ahora no hay bloqueos narrativos.
- `Ship_Root.prefab` separa la física del exterior. `Exterior.prefab` conserva el casco, cabina asimétrica, rampa y patas; cinco anclajes reciben los módulos. Las categorías tienen directorios propios con mallas voxel de caras planas, atlas de desgaste de 12 × 12 y escala de 5 cm por vóxel. Usa la convención local **+X proa, +Y cubierta, −Z costado visible**; el prefab adapta esos ejes al controlador de vuelo.
- Para sustituir una pieza, importa la nueva malla como prefab y reasigna la referencia en el catálogo. Conserva el origen del anclaje y el componente `ShipModuleVisual` con sus puntos de emisión, retroceso o efectos. Las cajas de colisión se declaran en ese componente y forman un solo cuerpo con la nave. La regeneración del Playground lee el catálogo existente.
- El camarote usa un corte separado con mamparo posterior, mandos, taller, espacio personal, bodega y esclusa. Conserva la distribución y los objetos interactivos al sustituir los módulos interiores de reactor o carga. La previsualización de ingeniería usa una cámara propia y un ensamblaje sin física.

## Sistemas reutilizados

- `NaveController` mantiene la única simulación de vuelo XY; consume los valores efectivos de Propulsión. El Reactor aplica `consumoBase / eficiencia × (1 + recargoBoost × intensidadBoost × (1 − ahorroBoost))`. En esta nave el combustible no se regenera al flotar; se repone mediante recargas de ruta o cápsulas almacenadas.
- `ResourceInventory` conserva las pilas cuando cambia la capacidad. Un espacio admite diez unidades de un mismo recurso. El inventario personal sigue sin límite. Una reducción de capacidad en el laboratorio conserva el exceso y bloquea la asignación de nuevos espacios.
- `CrewSession`, `ShipBoarding`, `CabinTerminal` y `GameplayPanels` siguen gestionando embarque, inventario y entrada. Los impactos de navegación reducen la integridad según el blindaje; los kits de reparación pueden devolver el casco a servicio. Reiniciar la ruta reposiciona la nave y restablece las balizas sin modificar su carga, integridad ni combustible.
- `ShipWeaponMount` aplica cadencia, alcance y daño con emisores de cada variante. Los disparos siguen la proa; `IShipDamageTarget` conecta el blanco del laboratorio y futuros receptores de combate espacial.
- `ShipSystems` valida la compra y prepara los componentes antes de escribir una instantánea en un archivo temporal. Solo tras guardar aplica el saldo y los módulos en memoria. Guarda ID, cinco niveles, combustible, integridad y bodega con identificadores de recurso. Campaña: `Application.persistentDataPath/overborne.json`. Playground: `Application.persistentDataPath/Playground/overborne.json`.

## Validación

- **Overborne → Validar nave modular** ejecuta comprobaciones de catálogo y pruebas en Play Mode del Developer Playground. En modo batch, usa `-batchmode -nographics -projectPath game -executeMethod ShipValidation.Run` sin `-quit`; la prueba devuelve código 0 o 1.
- `-batchmode -quit -projectPath game -executeMethod ShipValidation.RenderTiers` renderiza los cinco tiers con la cámara de ingeniería. Requiere dispositivo gráfico; guarda las imágenes en `OVERBORNE_RENDER_DIR` o el directorio temporal del sistema.
- En **F1 → Nave modular**, compara visualmente los cinco tiers en la galería. Prueba una mezcla T4/T2/T3/T5/T1 con los botones de cada categoría. En Ingeniería, confirma que girar o alternar la vista no modifica la nave.
- En **Hangar**, compara velocidad, aceleración y consumo con el mismo trayecto. En **F2**, verifica que soltar el mando en diagonal conserva la dirección de la inercia mientras la proa vuelve a horizontal. En el blanco orbital, compara el pulso T1 con T5. En tierra, usa **Impacto 25**, repara desde la bodega y comprueba que guardar/cargar reconstruye el estado.
- Las herramientas de desarrollo se compilan con `UNITY_EDITOR` o `DEVELOPMENT_BUILD`. El perfil de campaña excluye la escena del Playground.

## Alcance actual

El carguero y sus 25 módulos son assets voxel reemplazables. El escenario de campaña actual sigue siendo la ruta A–B, con suministros recogibles en los extremos. La IA, misiones de combate espacial y progresión narrativa de territorio quedan para sus sistemas de campaña; la prueba de fuego usa un blanco en el Playground.

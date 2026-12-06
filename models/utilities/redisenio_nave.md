# Overborne — Modular Spaceship Design, Stats & Upgrade System

## 1. Objetivo general

Diseñar e implementar un sistema integral de estadísticas, mejoras y evolución visual modular para la nave principal de Overborne.

La nave debe funcionar como un vehículo de exploración espacial, transporte de recursos, combate y base de operaciones móvil de la protagonista.

El jugador deberá poder mejorar independientemente diferentes sistemas de la nave utilizando recursos obtenidos durante la exploración, extracción y combate.

Cada mejora deberá producir:

- Cambios efectivos en las estadísticas.
- Cambios visibles en el modelo tridimensional.
- Cambios en el comportamiento de los sistemas correspondientes.
- Una sensación tangible de progresión tecnológica.

Antes de implementar, revisar toda la documentación Markdown del proyecto, arquitectura, convenciones, modelos, prefabs y mecánicas existentes.

Reutilizar los sistemas actuales. No crear implementaciones paralelas ni modificar funcionalidades ajenas innecesariamente.

## 2. Dirección artística de la nave

Rediseñar la nave siguiendo una estética de carguero espacial ligero, inspirada en la filosofía de diseño del Millennium Falcon, pero conservando una identidad original para Overborne.

La nave no debe parecer un cohete, avión, misil o caza convencional.

Debe parecer una máquina industrial habitable, modificada y reparada progresivamente por una piloto rebelde.

### Características estructurales

- Casco central ancho, compacto y aplanado.
- Silueta poligonal o semicircular construida mediante escalones voxel.
- Cabina de pilotaje asimétrica.
- Extensiones estructurales frontales cortas.
- Amplia sección habitable central.
- Motores horizontales en la parte posterior.
- Propulsores secundarios de navegación y estabilización.
- Compartimentos de almacenamiento.
- Placas de blindaje intercambiables.
- Antenas y componentes tecnológicos.
- Tren de aterrizaje retráctil.
- Compuerta o rampa de acceso.
- Puntos de instalación de armamento.
- Componentes mecánicos visibles.

### Estética visual

- Modelado 3D voxel tipo pixel-art.
- Geometría construida mediante cubos, prismas y formas escalonadas.
- Flat shading.
- Densidad voxel consistente con los personajes y enemigos.
- Texturas pixeladas de baja resolución.
- Materiales metálicos con desgaste estilizado.
- Silueta legible desde la perspectiva lateral 2.5D.
- Profundidad tridimensional visible sin sacrificar la claridad visual.
- Evitar superficies excesivamente suaves y detalles realistas.

### Paleta de colores

- Marfil envejecido.
- Gris grafito.
- Metal oscuro.
- Naranja industrial.
- Bronce desgastado.
- Cristales y visores cian.
- Propulsión energética cian.
- Iluminación auxiliar ámbar.

Los niveles tecnológicos avanzados podrán incorporar energía magenta y púrpura procedente de tecnología alienígena recuperada de los Penitentes.

Evitar que la nave final pierda su identidad original debido a las mejoras.

## 3. Diseño modular

La nave debe estar compuesta por un casco central permanente y diferentes componentes intercambiables.

No implementar la progresión mediante cinco modelos completos que se sustituyen automáticamente al alcanzar un tier general.

Implementar un sistema de ensamblaje modular en el que cada categoría de mejora tenga sus propias variantes visuales.

### Componentes principales

- Core Hull: estructura central permanente.
- Propulsion Module: motores y propulsores.
- Reactor Module: núcleo energético.
- Armor Module: placas de protección.
- Cargo Module: almacenamiento y ampliaciones.
- Weaponry Module: armamento.
- Interior: espacios habitables y estaciones.
- Landing Gear: tren de aterrizaje.
- Boarding Ramp: mecanismo de acceso.

Cada componente deberá disponer de puntos de anclaje estandarizados.

Las variantes de un componente deben poder sustituirse sin afectar a los demás componentes instalados.

Todos los modelos deben compartir una escala, orientación, densidad voxel y sistema de coordenadas consistente.

Validar que las combinaciones de componentes no generen intersecciones visuales importantes, bloqueen compuertas, impidan el movimiento interior o produzcan incompatibilidades físicas.

## 4. Categorías de estadísticas

Implementar exclusivamente cinco categorías principales de mejora.

Cada categoría tendrá cinco niveles independientes, desde T1 hasta T5.

### 4.1. Propulsion — Propulsión

Responsable del comportamiento físico y la capacidad de navegación.

Estadísticas:

- MaxSpeed: velocidad máxima normal.
- Acceleration: aceleración.
- RotationSpeed: velocidad angular.
- BoostMultiplier: multiplicador de impulso.
- AutoLevelTime: tiempo de recuperación de la orientación horizontal.
- AutoDeceleration: desaceleración automática.

Configuración inicial propuesta:

| Stat | T1 | T2 | T3 | T4 | T5 |
|---|---:|---:|---:|---:|---:|
| MaxSpeed | 18 | 22 | 26 | 30 | 36 |
| Acceleration | 10 | 12 | 15 | 19 | 24 |
| RotationSpeed | 270 | 300 | 330 | 380 | 440 |
| BoostMultiplier | 1.5 | 1.6 | 1.8 | 2.0 | 2.2 |
| AutoLevelTime | 1.2 | 1.1 | 1.0 | 0.9 | 0.7 |
| AutoDeceleration | 9 | 11 | 14 | 18 | 24 |

Evolución visual:

- T1: motores recuperados, pequeños y desgastados.
- T2: motores industriales reforzados.
- T3: sistema de propulsión dual y propulsores adicionales.
- T4: motores de plasma avanzados y conductos energéticos.
- T5: propulsión híbrida humana-alienígena con emisiones cian y púrpura.

Las mejoras deben modificar la respuesta real del sistema de vuelo, no únicamente sus valores mostrados en la interfaz.

### 4.2. Reactor — Reactor y autonomía

Responsable de la capacidad energética y autonomía de navegación.

Estadísticas:

- MaxFuel: capacidad máxima de combustible.
- FuelEfficiencyMultiplier: eficiencia energética.
- BoostFuelReduction: reducción del consumo adicional durante el impulso.

Configuración inicial:

| Stat | T1 | T2 | T3 | T4 | T5 |
|---|---:|---:|---:|---:|---:|
| MaxFuel | 100 | 130 | 170 | 220 | 300 |
| FuelEfficiencyMultiplier | 1.0 | 1.1 | 1.25 | 1.45 | 1.7 |
| BoostFuelReduction | 0% | 5% | 10% | 15% | 25% |

Evolución visual:

- T1: reactor básico con conductos expuestos.
- T2: núcleo reforzado.
- T3: reactor industrial avanzado.
- T4: núcleo de alta capacidad con iluminación energética.
- T5: reactor híbrido construido con tecnología penitente.

El reactor debe tener representación exterior e interior cuando corresponda.

Mejorar la capacidad máxima no debe generar combustible gratuitamente.

La eficiencia energética debe aplicarse al consumo base mediante una fórmula consistente y evitar aplicar multiplicadores duplicados.

### 4.3. Hull — Integridad estructural

Responsable de la resistencia de la nave frente a impactos, ataques y amenazas ambientales.

Estadísticas:

- MaxIntegrity: integridad máxima.
- DamageReduction: porcentaje de reducción del daño.

Configuración inicial:

| Stat | T1 | T2 | T3 | T4 | T5 |
|---|---:|---:|---:|---:|---:|
| MaxIntegrity | 100 | 140 | 190 | 250 | 330 |
| DamageReduction | 0% | 5% | 10% | 15% | 20% |

Evolución visual:

- T1: casco deteriorado y reparaciones improvisadas.
- T2: placas metálicas reforzadas.
- T3: blindaje compuesto en zonas vulnerables.
- T4: placas pesadas y protección estructural avanzada.
- T5: aleaciones alienígenas integradas con el casco original.

La mejora del casco deberá actualizar los colliders cuando sea necesario, sin generar inconsistencias con el tamaño real de la nave.

Aumentar la integridad máxima no debe reparar automáticamente el daño existente.

### 4.4. Cargo — Almacenamiento

Responsable de la capacidad del inventario interno de la nave.

Estadística:

- CargoCapacity: cantidad máxima de espacios de inventario.

Configuración inicial:

| Stat | T1 | T2 | T3 | T4 | T5 |
|---|---:|---:|---:|---:|---:|
| CargoCapacity | 40 | 60 | 90 | 120 | 160 |

Evolución visual:

- T1: pequeña bodega interna.
- T2: compartimento lateral adicional.
- T3: contenedores industriales externos.
- T4: ampliación modular de carga.
- T5: almacenamiento avanzado con tecnología alienígena.

La ampliación deberá reflejarse tanto en el exterior de la nave como en las zonas de almacenamiento interior cuando sea viable.

Los recursos almacenados deberán conservarse al instalar una mejora.

No crear un inventario nuevo ni perder los objetos existentes al modificar su capacidad.

### 4.5. Weaponry — Armamento

Responsable de la capacidad ofensiva durante el combate espacial.

Estadísticas:

- BaseDamage: daño base.
- FireRate: disparos por segundo.
- AttackRangeMultiplier: alcance relativo.

Configuración inicial:

| Stat | T1 | T2 | T3 | T4 | T5 |
|---|---:|---:|---:|---:|---:|
| BaseDamage | 10 | 15 | 22 | 32 | 45 |
| FireRate | 1.0 | 1.2 | 1.4 | 1.6 | 2.0 |
| AttackRangeMultiplier | 1.0 | 1.15 | 1.3 | 1.45 | 1.6 |

Evolución visual:

- T1: cañón básico compacto.
- T2: armamento reforzado.
- T3: sistema de torretas duales.
- T4: armamento energético avanzado.
- T5: armamento híbrido desarrollado con tecnología penitente.

Los modelos deben incluir puntos de emisión de proyectiles y efectos visuales correspondientes.

El armamento no debe dominar excesivamente la silueta de la nave. Su identidad principal debe continuar siendo la de un carguero espacial modificado.

Si el sistema de combate espacial todavía no está implementado, preparar la integración sin inventar un sistema de combate incompatible con la documentación existente.

## 5. Progresión tecnológica general

Las cinco categorías deben evolucionar de forma independiente.

La nave comienza con todos sus componentes en T1.

No exigir que todos los componentes alcancen un determinado nivel para mejorar otro, salvo requisitos explícitamente definidos por la progresión del juego.

Ejemplo de configuración válida:

- Propulsion: T4.
- Reactor: T2.
- Hull: T3.
- Cargo: T5.
- Weaponry: T1.

La nave deberá representar visualmente esta combinación y utilizar las estadísticas correspondientes.

### Tier general

Calcular el tier general mediante la parte entera del promedio de los niveles instalados.

GeneralTier = Floor(SumOfComponentLevels / 5)

El tier general será exclusivamente un indicador de progresión tecnológica.

No deberá determinar directamente:

- Las estadísticas efectivas.
- El modelo completo de la nave.
- El comportamiento de sus sistemas.
- La disponibilidad de componentes, salvo reglas explícitas de desbloqueo.

### Identidad de cada tier

- T1 — Outcast: nave recuperada, deteriorada e improvisada.
- T2 — Nomad: nave funcional preparada para exploración.
- T3 — Drifter: nave modular con mayor autonomía.
- T4 — Revenant: nave reforzada para territorios hostiles.
- T5 — Overborne: nave híbrida con tecnología humana y alienígena.

Cuando todos los componentes alcancen un mismo nivel, la composición visual debe transmitir claramente la identidad correspondiente.

Las configuraciones intermedias deben conservar una apariencia coherente.

## 6. Sistema de recursos y costos

Utilizar los recursos existentes del proyecto.

Recursos principales:

- Chatarra.
- Componentes tecnológicos.
- Mineral energético.
- Fragmentos basálticos.
- Cristales alienígenas.

El combustible refinado debe conservar principalmente su función como recurso consumible de navegación.

Costos iniciales propuestos para T1 a T2:

| Categoría | Chatarra | Componentes | Mineral | Basalto |
|---|---:|---:|---:|---:|
| Propulsion | 20 | 8 | 5 | 0 |
| Reactor | 10 | 8 | 20 | 0 |
| Hull | 30 | 0 | 0 | 15 |
| Cargo | 25 | 4 | 0 | 5 |
| Weaponry | 15 | 12 | 8 | 0 |

Los costos de los niveles posteriores deberán aumentar progresivamente.

Los niveles T4 y T5 podrán requerir cristales alienígenas, componentes especiales o tecnología recuperada de los Penitentes.

No introducir un sistema económico adicional exclusivamente para las mejoras.

Utilizar el inventario de la nave como fuente principal de recursos.

Todos los costos deben ser configurables y no estar definidos mediante valores rígidos dentro de la lógica de implementación.

## 7. Aplicación de mejoras

Las mejoras deben realizarse mediante el terminal de ingeniería ubicado dentro de la nave.

La nave deberá estar aterrizada y en una condición válida para aplicar modificaciones estructurales.

Flujo de mejora:

1. La protagonista entra en la nave.
2. Se dirige al terminal de ingeniería.
3. Selecciona una categoría.
4. Consulta el componente instalado.
5. Visualiza las características de la siguiente mejora.
6. Consulta las estadísticas actuales y futuras.
7. Previsualiza los cambios visuales.
8. Consulta los materiales requeridos.
9. Confirma la mejora.
10. Se validan los requisitos.
11. Se consumen los recursos.
12. Se actualiza el componente.
13. Se recalculan las estadísticas efectivas.
14. Se actualiza el modelo visual.
15. Se persiste el estado resultante.

La previsualización no debe modificar las estadísticas reales, consumir recursos ni alterar el estado persistente.

La aplicación de una mejora debe garantizar consistencia entre recursos consumidos, nivel instalado y estado de la nave.

Si una operación falla, no deben perderse recursos ni quedar mejoras aplicadas parcialmente.

Evitar confirmaciones duplicadas y ejecuciones simultáneas de la misma operación.

## 8. Integración con el sistema de navegación

Preservar el sistema de vuelo espacial arcade con inercia y autoestabilización de Overborne.

El comportamiento de navegación deberá consumir dinámicamente las estadísticas efectivas de Propulsion y Reactor.

Mantener:

- Desplazamiento libre sobre el plano XY.
- Orientación progresiva hacia la dirección solicitada.
- Aceleración gradual.
- Conservación temporal de inercia.
- Movimiento diagonal.
- Impulso adicional.
- Frenado activo.
- Desaceleración automática.
- Autoalineación horizontal.
- Flotación completamente estática.

Cuando el jugador deja de presionar una dirección, la nave debe desacelerar y enderezarse simultáneamente.

La corrección angular no debe introducir desplazamientos accidentales.

La última orientación horizontal válida deberá conservarse como referencia de reposo.

Los niveles superiores de propulsión deben mejorar progresivamente la sensación de control, velocidad y maniobrabilidad.

Mantener una única autoridad sobre la simulación física de la nave.

Los módulos visuales no deben modificar directamente la velocidad, orientación o posición física.

## 9. Animaciones y efectos dependientes de los componentes

Cada componente visual deberá proporcionar los elementos necesarios para sus efectos y animaciones.

### Propulsión

- Encendido de motores.
- Emisión energética.
- Aceleración.
- Boost.
- Frenado.
- Corrección angular.
- Flotación estable.
- Apagado.

### Reactor

- Pulsación energética.
- Intensidad luminosa.
- Actividad durante navegación.
- Retroalimentación de combustible bajo.
- Efectos tecnológicos según el nivel.

### Casco

- Representación visual de daño.
- Estados de integridad.
- Efectos de impacto.

### Almacenamiento

- Compuertas.
- Contenedores.
- Compartimentos interiores.

### Armamento

- Orientación de torretas cuando corresponda.
- Disparo.
- Retroceso estilizado.
- Emisiones energéticas.

Las animaciones, partículas y sonidos deben reaccionar a los estados reales de la nave.

No crear animaciones independientes que entren en conflicto con el controlador físico.

## 10. Interior de la nave

Mantener el interior completamente accesible para la protagonista.

Incluir:

- Cabina de pilotaje.
- Pasillo o área central.
- Terminal de ingeniería.
- Terminal de inventario.
- Compartimentos de carga.
- Reactor.
- Taller.
- Espacio personal.
- Compuerta de entrada y salida.

Los modelos exteriores e interiores deberán estar separados.

Cuando la protagonista entre en la nave, ocultar las secciones del casco orientadas hacia la cámara para permitir la exploración lateral 2.5D.

El interior debe conservar una distribución base estable, evitando reconstruir toda la escena cada vez que se instala una mejora.

Las ampliaciones y mejoras deberán actualizar únicamente las zonas interiores correspondientes.

No perder objetos, estados de interacción ni recursos almacenados durante las modificaciones visuales.

## 11. Arquitectura técnica

Respetar las convenciones arquitectónicas actuales del proyecto.

Separar claramente:

- Definiciones estáticas.
- Estado persistente.
- Reglas de mejora.
- Cálculo de estadísticas.
- Ensamblaje visual.
- Integración con sistemas jugables.
- Presentación.
- Persistencia.

Utilizar ScriptableObjects para las definiciones configurables cuando sean compatibles con la arquitectura existente.

### Estructura conceptual sugerida

- ShipUpgradeCategory
- ShipUpgradeDefinition
- ShipUpgradeCatalog
- ShipUpgradeState
- ShipUpgradeCost
- ShipStats
- ShipStatsCalculator
- ShipUpgradeService
- ShipUpgradeValidator
- ShipVisualAssembler
- ShipModuleSocket
- ShipUpgradeTerminal
- ShipUpgradePreview
- ShipSaveData

Estos nombres son referenciales. Adaptarlos a las convenciones reales del proyecto.

### Definición de mejora

Cada definición deberá contener:

- Identificador único.
- Categoría.
- Nivel.
- Nombre.
- Descripción funcional.
- Estadísticas efectivas.
- Recursos requeridos.
- Requisitos previos.
- Prefab visual exterior.
- Prefab visual interior opcional.
- Identificador del punto de anclaje.
- Configuración audiovisual.
- Condiciones de desbloqueo.

### Estado persistente

Guardar únicamente la información necesaria para reconstruir la nave:

- Identificador de la nave.
- Nivel instalado de cada categoría.
- Combustible actual.
- Integridad actual.
- Inventario y recursos asociados.
- Información adicional exigida por el sistema de persistencia existente.

No almacenar redundantemente las estadísticas calculadas o el tier general si pueden derivarse del estado de los componentes.

### Cálculo de estadísticas

Centralizar el cálculo de estadísticas efectivas.

Cada categoría deberá ser responsable de sus estadísticas correspondientes.

Los valores de cada nivel representan valores efectivos de reemplazo, no cantidades que deban sumarse a todos los niveles anteriores.

Evitar que una mejora de T3 acumule accidentalmente las estadísticas de T1, T2 y T3.

Notificar a los sistemas afectados cuando cambie la configuración de la nave.

El controlador de vuelo, sistema de combustible, sistema de daño, inventario y combate deberán consumir las estadísticas efectivas sin depender directamente del terminal de mejoras.

## 12. Jerarquía visual de Unity

Organizar el prefab principal mediante una estructura modular equivalente a:

Ship_Root
- Physics
- Core_Hull
- Exterior
  - Hull_Socket
  - Propulsion_Socket
  - Reactor_Socket
  - Cargo_Socket
  - Weaponry_Socket
- Interior
  - Cockpit
  - Cargo_Interior_Socket
  - Reactor_Interior_Socket
  - Engineering_Terminal
  - Inventory_Terminal
  - Living_Area
- Landing_Gear
- Boarding_Ramp
- Interaction_Points
- VFX_Sockets
- Audio_Sources

Mantener los puntos de anclaje estables.

Cada variante deberá respetar un origen, escala y orientación común.

No destruir ni reconstruir el objeto raíz de la nave al aplicar una mejora.

Sustituir exclusivamente el componente correspondiente y actualizar las referencias necesarias.

## 13. Interfaz del terminal de ingeniería

Crear una interfaz coherente con la estética retrofuturista voxel pixel-art de Overborne.

Utilizar:

- Fondos oscuros.
- Bordes pixelados.
- Indicadores cian.
- Iconos voxel.
- Colores de estado fácilmente distinguibles.
- Tipografía legible.
- Animaciones breves y funcionales.

La interfaz deberá mostrar:

- Modelo tridimensional de la nave.
- Tier tecnológico general.
- Cinco categorías de mejora.
- Nivel actual de cada categoría.
- Progresión visual mediante cinco indicadores.
- Nombre y descripción del componente.
- Estadísticas actuales.
- Estadísticas futuras.
- Diferencias entre valores.
- Materiales disponibles y requeridos.
- Requisitos de desbloqueo.
- Vista previa del cambio estructural.
- Acción de confirmar mejora.
- Indicador de nivel máximo.

Permitir observar la nave desde diferentes ángulos dentro de la previsualización, sin afectar la cámara de gameplay.

Mostrar únicamente la información relevante para la categoría seleccionada.

Evitar interfaces excesivamente cargadas.

## 14. Developer Playground

Actualizar el Developer Playground existente para incorporar una estación dedicada a la nave y sus mejoras.

Permitir:

- Visualizar todos los tiers completos.
- Modificar independientemente el nivel de cada categoría.
- Comparar variantes visuales.
- Cambiar componentes sin consumir recursos mediante herramientas de desarrollo.
- Probar las estadísticas resultantes.
- Pilotar cualquier configuración.
- Comparar aceleración y velocidad.
- Probar la autoestabilización.
- Probar autonomía y consumo.
- Probar resistencia estructural.
- Comprobar capacidad de almacenamiento.
- Probar armamento disponible.
- Acceder al interior de la nave.
- Visualizar ampliaciones internas.
- Restaurar la configuración inicial.
- Simular operaciones normales de mejora con consumo real de recursos.
- Validar guardado y carga.

Agregar indicadores de debugging para:

- Niveles instalados.
- Tier general.
- Estadísticas efectivas.
- Componentes visuales activos.
- Combustible.
- Integridad.
- Capacidad de carga.
- Velocidad.
- Aceleración.
- Orientación.
- Estado de navegación.

Las herramientas de desarrollo no deben incluirse en las compilaciones finales de producción.

## 15. Modelos y assets requeridos

Preparar los siguientes assets:

- Un casco central permanente.
- Cinco variantes de propulsión.
- Cinco variantes de reactor.
- Cinco variantes de blindaje.
- Cinco variantes de almacenamiento.
- Cinco variantes de armamento.
- Variantes interiores correspondientes cuando sean necesarias.
- Iconos de cada componente.
- Materiales voxel reutilizables.
- Efectos visuales de propulsión.
- Efectos visuales energéticos.
- Animaciones de compuertas y aterrizaje.

Organizar los archivos por categoría y tier.

Si no existen modelos artísticos definitivos, implementar variantes voxel provisionales que respeten la dirección visual establecida y que puedan sustituirse posteriormente sin modificar la lógica.

No utilizar primitivas genéricas sin identidad visual como resultado artístico definitivo.

## 16. Testing y validación

Implementar pruebas automatizadas donde corresponda para validar:

- Cálculo correcto de estadísticas.
- Independencia entre categorías.
- Cálculo del tier general.
- Validación de niveles previos.
- Validación de recursos disponibles.
- Consumo correcto de materiales.
- Rechazo de mejoras inválidas.
- Prevención de mejoras duplicadas.
- Prevención de niveles superiores al máximo.
- Consistencia ante operaciones fallidas.
- Conservación del inventario.
- Conservación de combustible e integridad actuales.
- Persistencia y reconstrucción del estado.
- Actualización de estadísticas al instalar componentes.
- Ausencia de efectos sobre otras categorías.

Realizar pruebas de integración y validación visual mediante el Developer Playground.

## 17. Criterios de aceptación

El sistema se considerará funcional cuando:

- Existan cinco categorías independientes con cinco niveles cada una.
- Cada mejora modifique las estadísticas correspondientes.
- Cada mejora tenga una representación visual identificable.
- Las combinaciones de componentes puedan ensamblarse correctamente.
- La nave conserve su identidad de carguero espacial voxel.
- Las mejoras se puedan aplicar utilizando recursos reales.
- Las operaciones inválidas no consuman materiales.
- Los sistemas jugables reaccionen a las estadísticas actualizadas.
- El vuelo conserve su comportamiento inercial y autoestabilización.
- El inventario conserve todos sus recursos al ampliar la capacidad.
- La protagonista pueda entrar, salir y explorar el interior.
- Los cambios persistan al guardar y cargar.
- Las mejoras puedan probarse cómodamente desde el Developer Playground.
- La arquitectura permita sustituir modelos y ajustar estadísticas sin reescribir el sistema.

## 18. Entregables

- Sistema funcional de estadísticas y mejoras.
- Definiciones configurables de los 25 niveles de componentes.
- Prefab modular de la nave.
- Variantes visuales voxel.
- Terminal de ingeniería.
- Sistema de previsualización.
- Integración con navegación, combustible, daño, inventario y combate.
- Persistencia.
- Estación de testing.
- Pruebas automatizadas correspondientes.
- Actualización de la documentación Markdown del proyecto.

Documentar las decisiones adoptadas, los componentes reutilizados, las funcionalidades pendientes y cualquier incompatibilidad encontrada.

El resultado final debe ser una nave que evolucione orgánicamente a lo largo del videojuego, tanto funcional como visualmente, manteniendo siempre la identidad de Overborne.

Priorizar una implementación sencilla, modular, mantenible y extensible. No introducir sistemas de rareza aleatoria, atributos secundarios innecesarios ni árboles de habilidades excesivamente complejos.
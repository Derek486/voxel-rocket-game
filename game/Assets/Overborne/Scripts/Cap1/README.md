# Capítulo I (`Cap1`) — Guía Técnica y Estado de Implementación

> **Rama**: `feat/cap1-max`

---

## 1. Regla de aislamiento

Todo el desarrollo del Capítulo I está **estrictamente aislado** en subcarpetas `Cap1/` dentro de `game/Assets/Overborne/`, sin modificar scripts, escenas ni prefabs previos del proyecto:

- `game/Assets/Overborne/Scripts/Cap1/` — Lógica de sesión, grafo, UI, vuelo, niveles a pie y builders de editor.
- `game/Assets/Overborne/Escenas/Cap1/` — Escenas del Capítulo I (`Overborne_Cap1_Hub.unity`, `Overborne_Cap1_Flight.unity`, `Overborne_Cap1_Scavenge.unity`, `Overborne_Cap1_Waves.unity`, `Overborne_Cap1_Merchant.unity`, `Overborne_Cap1_Workshop.unity`, `Overborne_Cap1_Boss.unity` al regenerar en Editor).
- `game/Assets/Overborne/Gameplay/Content/Cap1/` — `Cap1_MapGraph.asset`, nodos en `Nodos/`, `Cap1_WaveSet_Ruinas.asset`, `Cap1PanelSettings.asset` y materiales.

---

## 2. Estado de las Fases

| Fase | Estado | Resumen |
| --- | --- | --- |
| **Fase 1: Núcleo de sesión y Mapa de Nodos** | **Completada** | `Cap1SessionState` en memoria, grafo DAG abajo → arriba, UI Toolkit de mapa, Taller de Bel, Game Over y reinicio de run. |
| **Fase 2: Nivel de Nave (Vuelo A → B)** | **Completada** | Vuelo 2.5D libre 360° con Carguero Modular (`Exterior.prefab`), disparo 360° con ratón, consumo de combustible, obstáculos con colisión entre sí y deriva inversamente proporcional al tamaño, `Floating_Sentinel` táctico, partículas voxel y llegada al Punto B. |
| **Fase 3: Niveles a Pie (Recolección y Oleadas)** | **Completada** | Combate a pie con Bel (`Exploradora.prefab`), 6 variantes de Androides Penitenciales, nivel de Recolección en circuito circular de 5 salas y nivel de Oleadas de 3 salas con teletransportadores, fade-in de opacidad y puerta láser hacia Sala de Tesoros. |
| **Fase 4: Nivel Seguro (Mercader y Taller)** | **Completada** | Zonas seguras a pie sin combate: NPC Comerciante (`[Vigilante] Comerciante`) con compra/venta por CR, y Estación de Taller (`[Arconte] Técnico de Taller`) para reparación, repostaje, curación y mejoras conectadas a `Cap1SessionState.Upgrades`. |
| **Fase 5: Nodo Final (Jefe y Cierre Cap. I)** | **Implementada (pendiente de validación en Unity)** | Jefe Final **Mártir de Órbita** (`Mechanical_Martyr` 1.8x) con barra de vida 3D, partículas ascendentes, 4 ataques telegrafiados (Embestida con stun + aros cruzados, Golpe, Salto sin LOS y Rayo Láser barrido bloqueable por pilares), Sobrecarga al 50% HP con 2 centinelas, Motor Mejorado (`Propulsion/T5.prefab`) y cierre del Capítulo I. |

---

## 3. Arquitectura de Scripts (`game/Assets/Overborne/Scripts/Cap1/`)

### `Core/`
- **`Cap1Upgrades.cs`**: Niveles de mejora (`FuelTankLevel`, `HullArmorLevel`, `ThrusterEfficiencyLevel`, `BelVitalityLevel`, `WeaponDamageLevel`) y sus multiplicadores/bonos.
- **`Cap1SessionState.cs`**: Estado completo de la *run* en memoria (sin guardado en disco):
  - Combustible (`Fuel` / `MaxFuel`), Nave (`ShipIntegrity`, `ShipShield`), Bel (`BelHealth`), Créditos (`Credits`), Inventario (`Dictionary<string, int>` compatible con `ResourceDefinition`), nodos visitados/completados y `Upgrades`.
  - Reglas DAG: `CanTravelTo(nodeId)` exige que el nodo actual esté completado, que el destino esté en `NextNodes` y que no haya sido visitado (sin retroceso).
  - Derrota automática: `ConsumeFuel`, `DamageShip` y `DamageBel` disparan `OnGameOver` al llegar a `<= 0`.
- **`Cap1RunManager.cs`**: Singleton `DontDestroyOnLoad` que conserva `Session` entre escenas. Expone `StartNewRun()`, `TryLoadCurrentNodeScene()` y `ReturnToHubScene()`.

### `Map/`
- **`Cap1NodeDefinition.cs`**: `ScriptableObject` con `NodeId`, `DisplayName`, `NodeType` (`StoryStart`, `ShipFlight`, `GroundScavenge`, `GroundCombatWaves`, `SafeMerchant`, `SafeWorkshop`, `FinalBoss`), `Tier`, `NormalizedPosition`, `NextNodes`, `SceneName` y `LevelPrefab`.
- **`Cap1MapGraph.cs`**: `ScriptableObject` que contiene `StartNode`, `FinalNode` y la lista de nodos del grafo.

### `UI/`
- **`Cap1MapViewController.cs`**: Controlador UI Toolkit (`UIDocument`) en `Overborne_Cap1_Hub.unity`.
  - Pantallas: **Taller de Bel** (entrada), **Mapa de Nodos** (dibuja aristas con `Painter2D` y nodos posicionados de abajo hacia arriba), **Vista/Simulador de Nodo** (para nodos aún sin escena propia en Fases 4–5), **Game Over** y **Capítulo I Completado**.

### `Flight/` (Fase 2)
- **`Cap1ShipFlightController.cs`**: Movimiento libre 2D (`WASD`/Flechas + `Shift` turbo), límites dinámicos contra bordes visibles de cámara, apuntado 360° al cursor, disparo (`Clic` / `Espacio`), consumo continuo de combustible y daño por colisión.
- **`Cap1ShipProjectile.cs`**: Proyectil cinemático (`Rigidbody` + `SphereCollider` trigger) para jugador y centinelas; genera chispas al impactar.
- **`Cap1FlightObstacle.cs`**: Reutiliza prefabs de `Ambiente/Obstaculos/Prefabs/`. Gira aleatoriamente, se desplaza con velocidad inversamente proporcional a su escala, rebota contra bordes y contra otros obstáculos, y suelta cubos de escombros al destruirse.
- **`Cap1FlightSentinel.cs`**: Adaptación de `Floating_Sentinel.prefab` para vuelo: patrulla por waypoints aleatorios, esquiva obstáculos con `Physics.OverlapSphere`, reproduce clips legacy `Animation` existentes y dispara ráfagas irregulares.
- **`Cap1FlightGoalBeacon.cs`**: Trigger en Punto B (`Portal_Ascenso.prefab`) que llama `Session.CompleteCurrentNode()`.
- **`Cap1FlightLevelController.cs`**: Cámara de seguimiento horizontal, HUD minimalista en esquinas (progreso A → B, `COMB`, `NAVE`, `CR`) y modales de victoria / Game Over.
- **`Cap1FlightVfx.cs`**: Generador ligero de cubos voxel intangibles (escombros/humo al destruir y chispas del color del disparo).

### `Ground/` (Fases 3 y 5)
- **`Cap1GroundPlayerController.cs`**: Control de Bel (`Exploradora.prefab`) con `CharacterController` (`WASD` + `Shift` sprint), apuntado 3D al cursor, pistola (`Clic izq` / `Espacio`), golpe melee (`Clic der` / `F`), curación rápida con botiquín (`H`), modo sin armas para zonas seguras y conexión de su muerte a Game Over.
- **`Cap1GroundProjectile.cs`**: Proyectil a pie (`Rigidbody` cinemático + trigger) con chispas de impacto; daña a `Cap1GroundEnemy` y `Cap1BossController`.
- **`Cap1GroundEnemy.cs`**: Enemigos a pie (melee y a distancia) sin requerir NavMesh; incluye navegación por pasillos mediante línea de visión, hitbox extendido (~50%+ más amplio) y soporte para retardo de materialización.
- **`Cap1BossController.cs`**: Jefe Final (**Mártir de Órbita**, `Mechanical_Martyr` 1.8x) con barra de vida 3D, partículas cúbicas ascendentes (`Cap1RisingParticle`), 4 ataques con advertencias visuales en el suelo (Embestida con stun y aros dorados cruzados, Golpe, Salto fuera de línea de visión y Rayo Láser barrido cortado por pilares con `RaycastAll`), y fase de **Sobrecarga** al 50% HP invocando 2 `Floating_Sentinel`.
- **`Cap1UpgradedEnginePickup.cs`**: Pickup del **Motor Mejorado** (`Propulsion/T5.prefab`) en la cámara norte del jefe; al recogerlo desbloquea la extracción en la nave para cerrar el Capítulo I.
- **`Cap1GroundPickup.cs`**: Pickups de **Combustible** (aplica recarga instantánea al tanque de la nave), **Recursos** (`Chatarra`, `Componente tecnológico`, `Cristal alienígena`, `Botiquín de campo`) y **Créditos (CR)**.
- **`Cap1WaveSetDefinition.cs`**: `ScriptableObject` configurable con oleadas, prefabs enemigos y recompensas al completar.
- **`Cap1WaveSpawner.cs`**: Instancia oleadas de forma segura (bajo raíz inactiva para suprimir `GroundEnemy` heredado), reparte 15 enemigos en 3 oleadas (`4 + 5 + 6`) usando las 6 variantes (`Penitent_Flagellant`, `Penitent_Watcher`, `Penitent_Censer`, `Floating_Sentinel`, `Penitent_Archon`, `Mechanical_Martyr`) sobre plataformas teletransportadoras, abre `Cap1TreasureGate` y desbloquea la extracción al limpiar todas las oleadas.
- **`Cap1SpawnMaterializeEffect.cs`**: Anima la opacidad de `0 → 1` y un haz cian al teletransportarse cada enemigo, restaurando luego los materiales originales.
- **`Cap1TreasureGate.cs`**: Barrera láser roja que bloquea la Sala de Tesoros / Motor Mejorado hasta completar el combate.
- **`Cap1GroundExtractionPoint.cs`**: Zona de retorno junto a la nave aterrizada (`E` para extraer y volver al mapa o completar el capítulo).
- **`Cap1GroundLevelController.cs`**: Cámara de seguimiento en ángulo, HUD minimalista en esquinas, notificaciones de botín/oleadas/jefe y modales de extracción, Game Over y cierre del Capítulo I.

### `Trading/` (Fase 4)
- **`Cap1SafeStationInteractable.cs`**: Estación interactuable (`[E]`) con etiqueta flotante 3D sobre el NPC o terminal y orientación hacia Bel.
- **`Cap1SafeZoneController.cs`**: Controla las escenas seguras (`Mercader` y `Taller`), HUD minimalista e interfaces de compra/venta por `CR`, reparación, repostaje, curación y mejoras de estadísticas conectadas a `Cap1SessionState.Upgrades`.

### `Editor/`
- **`Cap1GroundArenaBuilder.cs`**: Construye:
  - El **complejo circular de 5 salas y pasillos** para Recolección (con tuberías, columnas, cajas apiladas y cero solapamiento de suelo).
  - La **arena de 3 salas** para Oleadas (Sala 1 llegada de nave, Sala 2 combate con 6 teletransportadores, Sala 3 tesoros tras barrera láser).
  - La **sala segura** (`BuildSafeZoneRoom`) para Mercader y Taller con mostrador comercial / mesa holográfica.
  - La **arena del Jefe Final** (`BuildBossArena`) de 3 salas (Sala 1 llegada, Sala 2 con 4 pilares sólidos de cobertura, Sala 3 cámara del Motor Mejorado tras barrera láser).
- **`Cap1EditorSetup.cs`**: Menú **`Overborne > Cap1 > Crear Escenas y Grafo (Todas las Fases)`**.
  - Crea/actualiza los 11 nodos (`Taller de Bel` → `Órbita Límite`), `Cap1_MapGraph.asset`, `Cap1_WaveSet_Ruinas.asset`, `Cap1PanelSettings.asset` y las 7 escenas registradas en `EditorBuildSettings`:
    - `Overborne_Cap1_Hub.unity`
    - `Overborne_Cap1_Flight.unity` (`Patrulla`, `Vigilancia`)
    - `Overborne_Cap1_Scavenge.unity` (`Chatarrería`, `Restos`, `Depósito`)
    - `Overborne_Cap1_Waves.unity` (`Ruinas`, `Búnker`)
    - `Overborne_Cap1_Merchant.unity` (`Mercader`)
    - `Overborne_Cap1_Workshop.unity` (`Taller`)
    - `Overborne_Cap1_Boss.unity` (`Órbita Límite`)

---

## 4. Cómo ejecutar y probar en Unity

1. Abrir el proyecto `game/` en Unity (`6000.6.12f1`).
2. Ejecutar en el menú superior para generar/actualizar todas las escenas y el grafo:
   **`Overborne > Cap1 > Crear Escenas y Grafo (Todas las Fases)`**.
3. Abrir `Assets/Overborne/Escenas/Cap1/Overborne_Cap1_Hub.unity` y presionar **Play**.
4. Navegar el mapa de abajo hacia arriba según el tipo de nodo (`Patrulla`/`Vigilancia` → Vuelo, `Chatarrería`/`Restos`/`Depósito` → Recolección, `Ruinas`/`Búnker` → Oleadas, `Mercader`/`Taller` → Zonas Seguras, `Órbita Límite` → Jefe Final y cierre del Capítulo I).

---

## 5. Contratos para enlazar con el Capítulo II

Al completar el nodo `Órbita Límite` (`Cap1NodeType.FinalBoss`), `Cap1SessionState.CompleteCurrentNode()` marca `IsChapterCompleted = true` y dispara `OnChapterCompleted`. Desde el modal final en `Cap1GroundLevelController` o `Cap1MapViewController` se puede enganchar directamente la transición de escena o carga de datos hacia el Capítulo II.

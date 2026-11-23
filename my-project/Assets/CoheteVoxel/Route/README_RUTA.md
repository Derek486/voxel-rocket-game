# Ruta voxel vertical A → B — modelos Blender

## Jugar

Abre `Assets/Escenas/SampleScene.unity` y pulsa **Play**. El nivel ya está instalado bajo `Ruta_Voxel_A_B`; no requiere ejecutar un generador en cada partida.

- **Espacio:** propulsión. **A/D:** inclinación por motores, solo en aire y con empuje.
- **R:** reiniciar desde A. Rueda del ratón: zoom; **C:** recentrar cámara.
- Sigue los cubos cian y cruza las balizas 1 → 2 → 3 → 4 → B.
- Asciende hasta Y = 96 m; desplazamientos laterales suaves entre X = −2 y +3 m. Balizas de 14 m de ancho y recogida de combustible de 10 m.
- Balizas alcanzadas cambian a verde. Entrar primero a B no termina la partida.
- Los tres depósitos voxel lima restauran hasta **100 unidades** al tocarlos; no empujan ni bloquean la nave.
- Si el depósito está lleno, la recarga se conserva. Cada recarga solo se consume una vez por intento, aunque toque varios colliders del cohete.
- Choques con obstáculos o salida de límites reinician desde A tras 1,5 segundos. R permite reiniciar inmediatamente.
- Cruzar B tras las cuatro balizas completa el nivel y detiene los motores. No exige aterrizar.

**Vuelo manual, no piloto automático.** Se conservan el Rigidbody, la cámara, el modelo voxel y los seis MeshCollider Convex del cohete. La regeneración pasiva queda en cero **solo en la instancia de esta escena**, para que las recargas tengan función. El prefab `Flight/CoheteJugador.prefab` conserva su configuración anterior.

## Elementos y tags

| Elemento | Tag | Collider | Comportamiento |
| --- | --- | --- | --- |
| Raíz `Nave` | `Player` (integrado en Unity) | Seis hulls Convex hijos, un Rigidbody raíz | Movimiento y combustible |
| Plataforma A | `LaunchPad` | Sólido existente | Despegue seguro |
| Balizas 1–4 | `RouteCheckpoint` | BoxCollider, Is Trigger | Progreso ordenado |
| Baliza B | `Finish` (integrado en Unity) | BoxCollider, Is Trigger | Victoria tras completar ruta |
| Depósitos | `FuelPickup` | BoxCollider, Is Trigger | Recarga limitada a capacidad |
| Piezas peligrosas | `Obstacle` | BoxCollider sólido por pieza | Colisión física y reinicio |
| Muelle lateral B | `Finish` en raíz | BoxCollider sólido | Superficie segura al costado, no bloquea el ascenso |

Los callbacks resuelven `other.attachedRigidbody` y verifican su tag `Player`: los colliders hijos de la nave pueden seguir en `Untagged`. No añadas un Rigidbody a cada pieza del cohete. Los obstáculos estáticos no necesitan Rigidbody: el de la nave permite disparar eventos físicos.

**Inventario vigente:** 5 balizas, 3 recargas, 12 obstáculos con 261 colliders peligrosos. Seis modelos generados en Blender: roca estratificada, asteroide mineral, columna fragmentada, portal de ascenso, satélite chatarra y cristales voxel. Fuentes `.blend`, exportaciones `.fbx`, generador y renders en **`../ObstaculosVoxel/`**, fuera del proyecto Unity.

Prefabs importados: **`Assets/CoheteVoxel/Route/BlenderObstacles/Prefabs/`**. Cada prefab conserva una instancia de su FBX y una partición de BoxColliders de los voxels sólidos. Los portales no usan una caja gigante que tape su abertura: se puede subir por el hueco central de 20 × 6 m. Nueve materiales URP remapeados desde Blender. Los prefabs primitivos anteriores se conservan como assets históricos, pero no se usan para estos doce obstáculos.

Marcos luminosos, rótulos y guía son decorativos, sin colliders sólidos. Controles, velocidad de desplazamiento, empuje total y damping se conservan. El perfil de giro se ajustó para maniobrar con menos pesadez, tanto en escena como en `Flight/CoheteJugador.prefab`:

| Parámetro | Antes | Perfil ágil |
| --- | ---: | ---: |
| Diferencia de empuje entre motores | 0,65 | 0,8 |
| Velocidad angular máxima | 1,2 rad/s | 1,6 rad/s |
| Respuesta de dirección | 5/s | 8/s |

El límite de giro aumenta un 33%; el tiempo nominal de respuesta de dirección baja de 0,2 a 0,125 s. El giro sigue requiriendo aire y motor encendido; no se agrega torque artificial. El menú **Tools → Cohete Voxel → Aplicar giro ágil sin guardar escena** actualiza solo esos tres valores en la nave abierta y permite conservar cualquier otro cambio pendiente del Editor.

## Scripts

En `Assets/Scripts/`:

- `RocketRoute.cs`: orden, victoria, fallo, límites, reinicio, ayuda y gizmos.
- `RocketRouteCheckpoint.cs`: `OnTriggerEnter`/`OnTriggerStay` y estado de cada baliza.
- `RocketFuelPickup.cs`: recarga única, giro solo del visual y reposición al reiniciar.
- `RocketRouteObstacle.cs`: `OnCollisionEnter` sobre cada pieza sólida.
- `RocketRouteTags.cs`: nombres de tags y resolución de la nave desde colliders compuestos.
- `NaveController.cs`: nuevas APIs `RestaurarCombustible`, `DetenerVuelo` y lectura de combustible; conserva controles y dinámica existentes.

En `Assets/CoheteVoxel/Editor/`:

- `RocketRouteSetup.cs`: crea materiales, prefabs y escenario editables.
- `RocketVerticalRouteSetup.cs`: importa FBX/materiales, crea los seis prefabs Blender y migra la ruta al trazado vertical, con respaldo de escena.
- `RocketRouteValidation.cs`: validación automatizada con física real en Play Mode.

## Editar y ampliar

1. Selecciona `Ruta_Voxel_A_B` para ver referencias, límites y gizmos de la ruta.
2. Mueve balizas desde `01_Balizas_Ordenadas`. El array `Puntos` determina su orden; no basta con cambiar nombres.
3. Mueve o duplica obstáculos desde `Route/BlenderObstacles/Prefabs`; balizas y recargas desde `Route/Prefabs`. En scripts de los nuevos objetos, asigna `Ruta` a la raíz del nivel. En obstáculos, asigna esa referencia en **cada caja** con `RocketRouteObstacle`.
4. Agrega nuevas balizas al array `Puntos` y nuevas recargas al array `Recargas` de `RocketRoute`. Este último permite reponerlas al reiniciar.
5. Mantén `Is Trigger` en balizas y recargas, desactivado en obstáculos. Asigna los tags de la tabla.
6. La guía es geometría estática de decoración: al mover balizas, ajusta sus cubos si quieres conservar el trazado visual.

Menú **Tools → Cohete Voxel → Importar obstáculos Blender y aplicar ruta vertical** importa y migra la ruta. Antes de modificar, respalda la escena en `../ObstaculosVoxel/UnityBackup/`. Si hay cambios sin guardar, espera o rechaza la operación. Una revisión ya aplicada se conserva sin regenerar ni sobrescribir tus modificaciones. Los assets existentes tampoco se reemplazan.

Trazado: **(0,12) → (3,30) → (−2,50) → (3,72) → (0,96)**. Límites X: −32…32 m; Y: −12…120 m. El muelle B está al costado, en (16,91), para no obstaculizar una llegada desde abajo.

## Pruebas

Menú **Tools → Cohete Voxel → Validar ruta A-B en Play Mode**. Sal de Play antes de ejecutarlo; las modificaciones realizadas por la prueba son transitorias y no se guardan en la escena.

Resultado: `route_validation.json`, **PASS, 50 comprobaciones** bajo Unity 6000.6.0f1. Comprueba referencias, tags, triggers, colliders sólidos, seis FBX Blender en doce instancias, trazado ascendente, anchos de balizas y recargas, orden, victoria, recarga desde cero, desbloqueo del motor agotado, límite de capacidad, no duplicación por colliders compuestos, reinicio manual, choque físico real, reinicio automático y límites. Consulta los seis hulls cada 0,25 m sobre la guía, con desplazamientos laterales de −4/0/+4 m y giros de −25/0/+25°.

Incluye además **ascenso continuo desde A con mando virtual, sin teletransportes**, durante aproximadamente **6,77 s** de simulación: cruza las cinco balizas, recoge las tres recargas y completa B. La ruta permite subir recto; no obliga a hacer desplazamientos laterales lentos para completarla.

La comparación de giro aplica el mismo mando durante 0,65 s a ambos perfiles: anterior **1,164 rad/s**, ágil **1,485 rad/s**, aproximadamente **28% más rápido** y por debajo del límite de 1,6 rad/s. Esta ejecución se realizó en una copia temporal del proyecto para conservar la escena abierta con cambios sin guardar.

Reproducción por consola, con el Editor del proyecto cerrado:

```bash
Unity -batchmode -nographics -projectPath /ruta/my-project \
  -executeMethod CoheteVoxelTools.RocketRouteValidation.InstallAndValidate \
  -logFile /ruta/unity-route-validation.log
```

No agregues `-quit`: la prueba entra a Play Mode y sale por sí misma con código 0/1.

**Alcance:** una parte de las pruebas traslada la nave entre zonas para aislar triggers y colisiones; otra completa el ascenso continuo con empuje real de un mando virtual. Las consultas ampliadas verifican espacio para maniobras suaves, pero no garantizan despeje para cualquier inclinación o velocidad. El pilotaje lateral completo con A/D y el balance subjetivo requieren revisión interactiva.

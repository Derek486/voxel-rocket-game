# Canon funcional y artístico

## Identidad
Overborne: ciencia ficción voxel 3D de lectura pixel-art, retrofuturismo industrial. Tierra invadida por extraterrestres que buscan someter humanos; Penitentes son sus androides militares. Bel (mecánica, piloto, coleta castaña rojiza, goggles cian, bufanda burdeos, chaqueta carbón, pantalón oliva) rescata a Ren, su hermano técnico de comunicaciones. El final es fijo: Ren escapa en la única cápsula; Bel muere manteniendo estable la nave dañada. Mensaje social: ayudar a otros según nuestras posibilidades, cooperar y defender la dignidad; el sacrificio extremo no es un deber moral.

## Controles y movimiento
- Terrestre 3D real: XZ suelo, Y salto; WASD/flechas, salto según binding existente. Sin apuntar, orientación hacia movimiento; mantener RMB apunta; LMB apuntando dispara, LMB sin apuntar melee. Strafe y marcha atrás según movimiento local respecto al objetivo; diagonales y salto. Raycast de cámara contra colisionadores válidos, fallback plano a profundidad del personaje, proyectil desde cañón en XYZ, obstáculo real bloquea. No autoaim.
- H cura a Bel consumiendo botiquín solo si falta vida; no hotbar. Pistola permanente, munición infinita, sin recarga/overheat. I inventario; E interacción; Esc retroceso; R rotar objeto o alternar preview según contexto. En terminal A/D tabs, Q/E subtabs Nave/Bel, W/S selección, Enter confirma (E de interacción no se propaga al menú). Confirmar bindings reales antes de modificar.
- Vuelo XY con inercia arcade, giro, boost, frenado, autoalineación y desaceleración al soltar. No interiores explorables de nave; embarque directo desde exterior. No inventario en vuelo. No curar casco ni cargar combustible en vuelo. Escudo automático tras intervalo sin daño; escudo absorbe antes del casco. Emergencia a 30% de velocidad sin boost con combustible cero; recuperación en checkpoint a validar. No consumo inmóvil/aterrizado.

## Inventario y comercio
Mochila espacial 4×5, 5×5, 5×6; tamaños 1×1, 1×2, 2×2; rotación, stack automático, movimiento y popup contextual. Baúl exterior de nave aterrizada: lista, slots lógicos por stack; depósito/retirada por cantidad, depósito de recursos, sobrante permanece. Créditos CR fuera de inventario. Compra/venta desde mochila, stock persistente configurable, precio fijo. No vender equipo permanente, módulos instalados ni claves narrativas. Servicios solo en estación habilitada con nave aterrizada; materiales directos del baúl. Refinamiento 1 mineral→10 combustible y reparación 1 chatarra→5 casco son balance provisional. Recursos: chatarra, componentes tecnológicos, mineral energético, fragmentos basálticos, cristales alienígenas.

## Progresión de nave (valores iniciales propuestos T1–T5)
Cinco categorías independientes, módulo visual por tier, núcleo fijo, 25 variantes, tier global floor(promedio) informativo. Nombres Outcast, Nomad, Drifter, Revenant, Overborne.
| Categoría | Estadística | T1/T2/T3/T4/T5 |
|---|---|---|
| Propulsión | velocidad | 18/22/26/30/36 |
| | aceleración | 10/12/15/19/24 |
| | giro | 270/300/330/380/440 |
| | multiplicador boost | 1.5/1.6/1.8/2/2.2 |
| | autoalineación segundos | 1.2/1.1/1/.9/.7 |
| Reactor | combustible máximo | 100/130/170/220/300 |
| | eficiencia | 1/1.1/1.25/1.45/1.7 |
| | ahorro boost % | 0/5/10/15/25 |
| | regen escudo/s | 8/10/13/16/20 |
| | demora regen s | 5/4.5/4/3.5/3 |
| Integridad | casco | 100/140/190/250/330 |
| | reducción daño % | 0/5/10/15/20 |
| | escudo máximo | 50/70/95/125/160 |
| Carga | slots | 40/60/90/120/160 |
| Armamento | daño | 10/15/22/32/45 |
| | cadencia | 1/1.2/1.4/1.6/2 |
| | alcance multiplicador | 1/1.15/1.3/1.45/1.6 |

Bel: arma única T1–T5 (daño 10/13/17/22/28, cadencia 2/2.2/2.5/2.8/3, velocidad proyectil 20/23/26/30/35). Mochila T1–T3, costos tentativos T2 20 chatarra+5 componentes, T3 40 chatarra+10 componentes+3 cristales. Supervivencia (vida/resistencia/curación) fue propuesta visual, no balance cerrado: conservar si existe y es coherente; no inventar tiers ni costos definitivos.

## Enemigos (balance de partida, verificar)
| Tipo | HP | Daño | Velocidad | Poise | Rol |
|---|---:|---:|---:|---:|---|
| Watcher |40|8|3|15|patrulla, tiro único|
| Censer |55|12|1.8|25|orbe AoE, cura aliados|
| Flagellant |50|14|5.5|20|melee, dash/combo|
| Archon |130|22|2|65|élite, ráfagas y aura +15% no acumulable|
| Floating Sentinel |35|7|4.5|12|vuelo, reposicionamiento 3D|
| Mechanical Martyr |160|30|1.2|90|tanque, slam, sobrecarga señalizada|
Rangos R1–R3 salvo Archon R3–R4. Multiplicadores R1/R2/R3/R4: HP 1/1.3/1.7/2.2; daño 1/1.25/1.5/1.8; cadencia 1/1.1/1.2/1.25; velocidad proyectil 1/1.15/1.3/1.4; poise 1/1.4/1.8/2.2; movimiento 1/1.05/1.1/1.1. Color de proyectil por daño efectivo: ámbar 1–10, naranja >10–20, rojo >20–35, magenta >35; velocidad independiente. Poise separado de HP, decae tras .75s sin daño (provisional), stun corto al umbral, inmunidad temporal, preservar progreso de windup/cooldown, sin stun lock. IA predictiva con error configurable, no homing después de lanzar.

## UI y mapa
HUD terrestre vida + botiquines/H; HUD nave escudo cian, casco rojo, combustible ámbar. Crosshair angular pequeño, oculto fuera de aim, rojo objetivo hostil, bloqueo ámbar si cañón obstruido, expansión visual de disparo, hitmarker blanco y stun ámbar por eventos reales. Terminal única Comprar/Vender/Ingeniería; dentro Ingeniería selector Nave/Bel, categorías/niveles izquierda, modelo real centro, estadísticas actual→siguiente y costo derecha; no segundo modal; popup compacto solo confirmación/cantidad. Servicios habilitados por estación. Mapa de solo lectura con ubicación y recorrido. Doce etapas consecutivas conectadas por vuelo, aproximación y aterrizaje. Menú Continuar/Nueva partida/Configuración/Créditos/Salir.

## Entorno y puesta en escena

Tierra de concreto desgastado, óxido y polvo. El ascenso atraviesa nubes hasta el horizonte orbital; las estaciones humanas son modulares y usadas. La ocupación injerta tecnología alienígena en estructuras humanas hasta llegar a la Ciudadela, monumental y oscura, con energía púrpura. El regreso invierte la transición atmosférica. Orientar con geometría, luces integradas y composición. Los controles se indican solo mediante prompts contextuales o radio; evitar textos flotantes y cortes de cámara independientes.

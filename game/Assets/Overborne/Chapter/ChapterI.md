# Overborne · Capítulo I — Más allá del horizonte

## Entrada y alcance

- En **Unity 6000.6.0f1**, abre **Overborne → Capítulo I → Abrir** y pulsa **Play**. La escena `Assets/Overborne/Escenas/Overborne_ChapterI.unity` figura como entrada en Build Profiles.
- El prólogo dura 17 segundos; el epílogo, 10. **E / Enter / Esc** permite omitirlos. **M** abre la carta; **Esc** abre la pausa si no hay una interfaz de inventario activa.
- Objetivo de diseño: **20–30 minutos** para una primera partida con exploración. La duración real depende de los desvíos, los atraques, los encuentros y la mejora que elija el jugador. Falta medir primeras partidas con jugadores.

## Decisiones de diseño

- La carta muestra cuerpos y nombres, posición, selección, visitas y enlaces. La información de cada zona se descubre al llegar. Las rutas son bidireccionales; el coste se muestra en la confirmación.
- Para saltar a Nox se necesitan **dos de los tres ecos exteriores**: sirven Neral, K-17 y Eryon. Cada eco se registra en un transmisor al superar el sector. Esto permite combinar rutas entre Vesper y Kael y también volver por suministros. En Nox hay que derrotar al destacamento y usar el transmisor final.
- El salto consume combustible y deja la nave en aproximación aérea. Desciende sobre el atraque iluminado, reduce la velocidad y pulsa **E** cuando aparezca **Estacionar**. El controlador frena, nivela el casco y completa el descenso. **E** desembarca cuando la nave está estable. Si falta combustible para maniobrar o saltar, o el casco queda inoperativo, **J** solicita un remolque cuando se ofrezca.
- Desde los mandos, **H** cura a la piloto con un botiquín de la mochila; **F** reposta y **T** repara desde el baúl o la mochila. Las mejoras de Nave y Bel se instalan desde **Comercio → Ingeniería** en Vesper y Kael, con la nave en el atraque local y pagando con los recursos de la mochila. Kael también permite fracturar una veta con **G** y recuperar lo extraído a pie. Las mejoras son opcionales para llegar a Nox.
- La cámara ortográfica se aproxima al plano lateral en vuelo y recupera la inclinación 2.5D al desembarcar. Cada zona conserva su paleta, siluetas y capas de fondo. El HUD de vuelo muestra escudo, integridad y combustible; el de tierra, vida y botiquines. **Configuración → Controles** permite reasignar **H**.

## Guardado y edición

- `Application.persistentDataPath/chapter-one.json` usa el guardado atómico v4. Incluye ubicación, visitas, ecos, cierre, suministros restantes, vetas abiertas, enemigos derrotados, combustible, integridad, salud, mejoras, mochila, baúl, Credits, existencias y recompensas. Las asignaciones de acceso de guardados anteriores se ignoran. El escudo es un estado transitorio que comienza lleno al abrir la escena.
- Se guarda en llegadas, ecos, extracciones, derrotas, mejoras y al volver al menú, además del guardado periódico si hubo cambios. Continuar coloca la nave en la entrada de la última ubicación; si la piloto estaba fuera de combate, reaparece a los mandos. No se guarda la posición exacta ni el daño parcial de los enemigos que sigan vivos. Los puntos de retorno a pie son locales a la visita.
- La ruta de vuelo A–B y el Developer Playground se abren por separado. Sus guardados anteriores no se importan a la campaña. Nueva partida pide confirmar antes de sustituir un guardado del capítulo.
- Para editar el grafo usa `Capítulo I · Estado y navegación` en la escena. Cada `ChapterLocation` incluye su `Landing Deck`: el colisionador horizontal que habilita el atraque asistido. **Overborne → Capítulo I → Regenerar escena de campaña** reconstruye la escena y el arte derivado desde `Chapter/Editor/`. Conserva IDs estables al mover suministros o enemigos para mantener su estado en partidas existentes.
- Los catálogos de `Gameplay/Content/Comercio/` se asignan al componente `Merchant` de cada NPC o terminal. Usa un ID único y estable por comerciante y una entrada por recurso. `Offered` habilita la compra con stock finito; `Accepted` acepta ventas al precio indicado, sin reponer la oferta. Activa `protectedNarrative` en los recursos de historia que el jugador no debe vender. Para cada servicio, configura un precio mayor que cero, un recurso como `Icon Source` y el volumen de atraque local en `Service Area`.

## Validación y pendientes

- Recorrido de referencia: **Órbita → Vesper → Neral → Vesper → K-17 → Nox**. Variante: **Órbita → Kael → Eryon → Kael → K-17 → Nox**. Verifica salto, consumo, pausa, guardado y remolque; en Vesper prueba **E** para atracar y desembarcar, recoge recursos en la mochila y compra **Pistola T2** en **Comercio → Ingeniería → Bel**.
- Pendientes de producción: calibración de la duración y dificultad con jugadores, pasada visual en distintas resoluciones y mezcla de música, ambientes y voces. Las transmisiones se presentan como texto; los sonidos funcionales provienen de los sistemas existentes.

# Overborne · Capítulo I — Más allá del horizonte

## Entrada y alcance

- En **Unity 6000.6.0f1**, abre **Overborne → Capítulo I → Abrir** y pulsa **Play**. La escena `Assets/Overborne/Escenas/Overborne_ChapterI.unity` figura como entrada en Build Profiles.
- El prólogo dura 17 segundos; el epílogo, 10. **E / Enter / Esc** permite omitirlos. **M** abre la carta; **Esc** abre la pausa si no hay una interfaz de inventario activa.
- Objetivo de diseño: **20–30 minutos** para una primera partida con exploración. La duración real depende de los desvíos, los atraques, los encuentros y la mejora que elija el jugador. Falta medir primeras partidas con jugadores.

## Decisiones de diseño

- La carta muestra cuerpos y nombres, posición, selección, visitas y enlaces. La información de cada zona se descubre al llegar. Las rutas son bidireccionales; el coste se muestra en la confirmación.
- Para saltar a Nox se necesitan **dos de los tres ecos exteriores**: sirven Neral, K-17 y Eryon. Cada eco se registra en un transmisor al superar el sector. Esto permite combinar rutas entre Vesper y Kael y también volver por suministros. En Nox hay que derrotar al destacamento y usar el transmisor final.
- El viaje consume combustible y deja la nave en aproximación aérea. En campaña, descender sobre una cubierta despejada a corta distancia activa el atraque asistido: el controlador de vuelo nivela el casco y completa el descenso, y volver a maniobrar cancela la aproximación. Ataques, impactos y peligros usan el daño existente. Si no alcanza el combustible para maniobrar o costear ninguna salida, o el casco queda inoperativo, **H** ofrece un remolque a la entrada local y un mínimo de combustible e integridad. Es un servicio de emergencia repetible: no entrega cápsulas, kits ni otros objetos.
- Vesper concentra herramientas, cápsulas y materiales de recuperación. Kael deja fracturar una veta desde el carguero con **G** y recuperar lo extraído a pie. Los catálogos existentes determinan costes y estadísticas; los materiales permiten probar mejoras sin exigirlas para abrir Nox. Los kits y las cápsulas se usan desde el baúl exterior; Ingeniería conserva los flujos de mejoras de nave y pistola. La ampliación de mochila se compra desde **Baúl → Gestión**.
- La cámara ortográfica mantiene el plano lateral y una inclinación suficiente para leer la profundidad transitable. La nave, el camarote, la piloto, las armas y los Penitentes son los modelos existentes. Cada zona usa una paleta, siluetas, estructuras y capas de fondo propias. Prólogo y epílogo se componen en el motor con la nave modular, cortes de cámara y transmisiones subtituladas.

## Guardado y edición

- `Application.persistentDataPath/chapter-one.json` usa el mismo guardado atómico de nave, en formato v4. Incluye ubicación, visitas, ecos, cierre, suministros restantes, vetas abiertas, enemigos derrotados, combustible, integridad, salud y mejoras, mochila, accesos rápidos, baúl, saldo en Credits, existencias y recompensas comerciales reclamadas. Un guardado anterior sin estado comercial empieza con 0 CR y las existencias iniciales.
- Se guarda en llegadas, ecos, extracciones, derrotas, mejoras y al volver al menú, además del guardado periódico si hubo cambios. Continuar coloca la nave en la entrada de la última ubicación; si la piloto estaba fuera de combate, reaparece a los mandos. No se guarda la posición exacta ni el daño parcial de los enemigos que sigan vivos. Los puntos de retorno a pie son locales a la visita.
- La ruta de vuelo A–B y el Developer Playground se abren por separado. Sus guardados anteriores no se importan a la campaña. Nueva partida pide confirmar antes de sustituir un guardado del capítulo.
- Para editar el grafo usa `Capítulo I · Estado y navegación` en la escena; cada `ChapterLocation` expone sus datos de carta y su contenido local. **Overborne → Capítulo I → Regenerar escena de campaña** reconstruye la escena y el arte derivado a partir de `Chapter/Editor/`; sobrescribe las ediciones de ese trazado hechas directamente en la escena. Conserva IDs estables al mover suministros o enemigos para mantener su estado en partidas existentes.
- Los catálogos de `Gameplay/Content/Comercio/` se asignan al componente `Merchant` de cada NPC o terminal. Usa un ID único y estable por comerciante y una entrada por recurso. `Offered` habilita la compra con stock finito; `Accepted` acepta ventas al precio indicado, sin reponer la oferta. Activa `protectedNarrative` en los recursos de historia que el jugador no debe vender. Para cada servicio, configura un precio mayor que cero, un recurso como `Icon Source` y el volumen de atraque local en `Service Area`.

## Validación y pendientes

- Prueba de integración en Play Mode: menú y prólogo por teclado, salto y consumo, atraque en Vesper, recogida, acceso exterior al baúl, compra de pistola T2 en Ingeniería, extracción con el pulso en Kael, retroceso, persistencia, recuperación por remolque y cierre de Nox. La prueba resuelve los encuentros mediante las APIs de daño para comprobar el avance del capítulo; no mide la dificultad del combate.
- Recorrido de referencia: **Órbita → Vesper → Neral → Vesper → K-17 → Nox**. Variante: **Órbita → Kael → Eryon → Kael → K-17 → Nox**. En cualquier salto comprueba consumo, regreso, pausa y una recarga desde el menú; en Vesper comprueba atraque, mochila, baúl e Ingeniería.
- Pendientes de producción: calibración de la duración y dificultad con jugadores, pasada visual en distintas resoluciones y mezcla de música, ambientes y voces. Las transmisiones se presentan como texto; los sonidos funcionales provienen de los sistemas existentes.

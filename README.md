# Overborne

## Juego

Abre `game/` desde Unity Hub con **Unity 6000.6.0f1**. En Unity, usa **Overborne → Capítulo I → Abrir** o abre [`Overborne_ChapterI.unity`](game/Assets/Overborne/Escenas/Overborne_ChapterI.unity) y pulsa **Play**. Esta es la escena de entrada del build de campaña.

**Capítulo I — Más allá del horizonte.** Escapa de la Tierra a bordo del **Outcast**, explora una región sin cartografiar y busca señales para continuar. **M** abre la carta estelar; puedes consultarla a pie, pero el salto se confirma desde los mandos. Si el vuelo te deja sin salida, el carguero puede pedir un remolque de emergencia con **H** cuando se ofrezca en pantalla.

Consulta las [decisiones de diseño, guardado y validación del capítulo](game/Assets/Overborne/Chapter/ChapterI.md).

| Acción | Teclado y ratón | Mando |
| --- | --- | --- |
| Vuelo XY | WASD o flechas | Stick izquierdo |
| Boost (con dirección) | Shift | Gatillo derecho |
| Freno activo | Espacio | Gatillo izquierdo |
| Pulso de la nave (sigue la proa) | G o clic izquierdo | — |
| Combate a pie | Apuntar con el ratón: clic izquierdo para golpear, mantener clic derecho para disparar; R recarga | — |
| Entrar al camarote / salir al exterior, en tierra | F / E | — |
| Mochila / baúl exterior, a pie | Tab / E junto a la compuerta de carga | — |
| Comercio, a pie | E junto a un comerciante | — |
| Accesos rápidos, a pie | 1–4 | — |
| Retorno de vuelo / recarga o reaparición a pie | R | Start en vuelo |
| Mapa, pausa y navegación de menús | M, Esc; WASD/flechas y E/Enter | — |
| Zoom / centrar cámara | Rueda / C | Cruceta vertical / pulsar stick derecho |

Suelta la dirección para que la nave desacelere por inercia mientras vuelve a quedar
horizontal. Para aterrizar, desciende hasta tocar una superficie y suelta el movimiento.
El perfil compartido de vuelo es `game/Assets/Overborne/Configuracion/NaveArcade.asset`.

La [escena A–B histórica](game/Assets/Overborne/Escenas/Overborne.unity) sigue disponible en el editor para revisar la ruta original.

## Ingeniería del carguero

1. Aterriza, pulsa **F** y acércate al terminal **Ingeniería**. Ábrelo con **E**.
2. Elige **Propulsión**, **Reactor**, **Casco**, **Bodega** o **Armamento**. Cada sistema sube de T1 a T5 por separado. El tier mostrado es el promedio entero: Outcast, Nomad, Drifter, Revenant y Overborne.
3. Gira el modelo 3D con los controles de la vista. Compara la pieza instalada con la siguiente, sus estadísticas y los materiales.
4. Si faltan materiales, sal por la esclusa y deposítalos en el **baúl exterior**. Cada pila ocupa un espacio; el límite por pila depende del objeto. Desde el baúl también puedes usar cápsulas de combustible y kits de reparación.
5. Confirma en **Ingeniería**. La compra guarda la configuración junto con la bodega, combustible e integridad. Aumentar los máximos no repone combustible ni repara el casco.

Consulta la [implementación y validación de la nave](models/utilities/implementacion_nave.md) para ajustar costos, sustituir prefabs o ejecutar las pruebas.

## Mochila y baúl exterior

- **Tab**, a pie: abre o cierra la mochila. Usa **WASD** o las **flechas** para navegar y **E / Enter** para abrir el menú de un objeto o confirmar. **Esc** vuelve un paso o cierra el panel.
- **Mover:** desplaza la previsualización con las direcciones y gira con **R**. El contorno cian indica que el objeto cabe; el rojo indica una posición inválida. **E / Enter** coloca el objeto y **Esc** lo deja en su posición original.
- **Asignar acceso rápido:** elige una de las cuatro posiciones. Si está ocupada, puedes reemplazar o liberar el acceso. Usa **1–4** al volver a explorar. Usa **clic central** con el escáner equipado para buscar suministros.
- **E** junto a la compuerta lateral de la nave aterrizada abre el baúl. Desde el borde derecho de la mochila, pulsa **D / →** para pasar a la lista y **A / ←** para volver. Abre el menú de un objeto para almacenar o recuperar una unidad o la pila completa.
- En la lista del baúl, sube hasta **Gestión** y pulsa **E / Enter** para depositar materiales en bloque o comprar la siguiente ampliación de mochila. **Bodega / Cargo** en Ingeniería amplía el baúl. La partida guarda ambos inventarios, la distribución, los accesos y los niveles.

## Combate a pie

Usa **clic izquierdo** para golpear cuerpo a cuerpo. La pistola energética está disponible desde el inicio y no ocupa espacio en la mochila. Mantén **clic derecho** para disparar. La recarga se inicia al agotar las cargas; pulsa **R** para recargar antes o reaparecer si caes.

Deposita materiales en el baúl exterior y compra **T2–T5** desde **Ingeniería → Pistola** en el camarote. Cada mejora guarda el nivel, los recursos y la salud actual en la misma partida. La recarga y las cargas se reinician al cargar.

El asset [`Balance de combate`](game/Assets/Overborne/Gameplay/Content/Balance%20de%20combate.asset) define costes, estadísticas, pulsos, multiplicadores y umbrales de peligro. Cada prefab Penitente define sus estadísticas y rangos disponibles en **Ground Enemy → Definition**. La salud máxima y el daño aplicado se redondean a puntos enteros; los umbrales de peligro usan el daño efectivo antes de redondear. El Arconte R4 coordina a aliados cercanos: la pulsación marca la orden de ataque y su **+15 % de daño** deja de aplicarse fuera de alcance o al derrotar al comandante.

Los impactos acumulan poise por separado: daño del ataque × multiplicador del nivel de pistola (×1 inicial). El umbral de cada rango en **Balance de combate → Ranks → Poise** se ajusta según el `NaturalPoiseThreshold` de cada prefab: 15 conserva el umbral de referencia. La acumulación empieza a bajar tras 0.75 s sin impactos. Solo al alcanzar el umbral se aturde al enemigo; después, la inmunidad bloquea la acumulación, pero no el daño a la salud.

## Comercio

- A pie, acércate hasta ver **[E] Comerciar**. El terminal de Vesper queda entre el atraque y la primera galería de carga. Kael tiene un prospector junto al dique, con otro catálogo.
- Usa **A/D** o **←/→** para alternar **Comprar / Vender**, y **W/S** o **↑/↓** para recorrer la lista. **E / Enter** abre la cantidad y confirma; **Esc** cancela o sale. Las compras y ventas usan la mochila personal. Los productos agotados no se reponen.
- Los **Credits (CR)** se guardan con la partida y no ocupan casillas. Puedes obtenerlos vendiendo, explorando la plataforma de órbita o registrando ecos. En Vesper puedes pagar combustible y reparación por unidad, con la nave aterrizada en la estación.

## Developer Playground

En Unity, abre **Overborne → Abrir Developer Playground** o la escena
[`Overborne_DeveloperPlayground.unity`](game/Assets/Overborne/Escenas/Overborne_DeveloperPlayground.unity) y pulsa **Play**.
**F1** abre el panel de pruebas: teletransporte, vida y combustible, recursos, enemigos e IA, colliders, hitboxes, reinicios y telemetría.
La escena queda fuera del perfil de campaña. Para ejecutarla como jugador independiente, inclúyela en un perfil separado con **Development Build**.

| Prueba | Controles |
| --- | --- |
| A pie | WASD, Shift para correr, Espacio para saltar, E para interactuar, Tab para la mochila |
| Combate | **F1 → Combate → T1–T5** cambia el nivel y muestra estadísticas. Cierra F1 para disparar, probar la cadencia y recargar |
| Poise y aturdimiento | Elige tipo y **Rango**, luego usa **Impacto de prueba** o **Ráfaga de 4 s** a la cadencia del arma. Activa **Reponer vida tras impactos de prueba** para observar varias ventanas de inmunidad en el mismo enemigo |
| Proyectiles y mando | **Pulso lento / rápido** compara Arconte y Flotante. **Escuadra con comandante** activa el Arconte R4: observa `+15 % mando` y usa **Derrotar** para ver cómo desaparece |
| Mejora de pistola | **Materiales pistola** llena el baúl con el coste pendiente. **Ingeniería → Pistola** usa el flujo real |
| Nave | E en el embarque; WASD/flechas para volar, Shift para boost, Espacio para frenar, R para reiniciar |
| Dentro de la nave | F, en tierra y con la nave estable, lleva al camarote. Comprueba que Tab y 1–4 no abren ni activan el inventario |
| Inventario | **F1 → Puesto de inventario** lleva a las muestras del Hangar. **Daño 35** permite probar un botiquín; **Materiales mochila** abastece la próxima mejora. Compra en el baúl desde **Gestión → Mejorar mochila** |
| Baúl | **Bodega −/+** en el panel F1 cambia el nivel de Cargo. **Reiniciar inventarios y muestras** vacía ambos inventarios, vuelve a mochila T1 y repone las muestras del Hangar |
| Comercio | **F1 → Puesto comercial** lleva al terminal del Hangar. En **Comercio**, usa **Reiniciar stock** para empezar con 250 CR. Compra los dos botiquines de una vez, véndelos y vuelve a **Comprar** para comprobar el agotamiento. **0 CR** y **Llenar mochila** preparan rechazos; **Preparar nave** deja combustible e integridad por reponer. **Cargar nave** recupera saldo, mochila, existencias y estadísticas de la última operación confirmada |
| Salida | E en la esclusa, o E desde los mandos con la nave aterrizada y la salida libre |
| Nave modular | **F1 → Nave modular** lleva a la galería T1–T5. En el bloque de herramientas de nave, elige un preset o combina categorías con `−` / `+` |
| Prueba de mejoras | **Materiales siguiente nivel** abastece la bodega de la categoría elegida; **Ingeniería** abre el flujo real de compra. **Guardar nave / Cargar nave** usa el guardado aislado del Playground |
| Prueba de vuelo y pulso | **Pilotar**, **F2** para telemetría y **G** para disparar. El blanco está a la izquierda de las balizas, a unos 7 m de altura. **Impacto 25** prueba mitigación |

**Flujo rápido:** en el puesto de inventario, recoge mineral, escáner y botiquín. Abre la mochila con **Tab**, mueve y rota el escáner, y asígnalo a un acceso rápido. Guarda el mineral con **Almacenar**, pasa a la lista del baúl y usa **Recuperar**.
Embarca y entra al camarote con **F** para comprobar que se ocultan los accesos; sal por la esclusa. En **Combate**, prueba los disparos, la recarga, el daño recibido
y **F1 → Estación actual** para repetir. En **Animaciones**, abre el visor con **E**.

El Playground usa al **Piloto Rebelde** a pie y el nuevo carguero en el Hangar. En
**Enemigos** están los seis androides penitenciales; usa **F1** para desactivar la IA,
desplegar una unidad y elegir su rango. **Combate** empieza con Vigía y Flotante; los otros
cuatro se pueden activar desde el mismo panel. **Animaciones** permite revisar los clips del
piloto y de cada androide, además de la escotilla de la nave y la compuerta.

**Validación de poise:** aplica un impacto T1 al Vigía y espera: la acumulación empieza a bajar después de 0.75 s. Desde su alcance y con IA activa, aplica dos impactos seguidos durante la preparación: el porcentaje queda fijo durante el aturdimiento y el aviso de reanudación; después avanza sin volver a cero. Si el aturdimiento llega tras el ataque, el cooldown sigue corriendo y el contador de ataques no vuelve a subir hasta la siguiente ejecución. Repite con un rango alto y una ráfaga: los impactos durante la inmunidad quitan vida sin acumular poise, y el enemigo puede seguir atacando.

**Validación de vuelo:** en el Hangar, embarca y activa los vectores con **F2** sin bloquear
los mandos. El panel muestra estado, entrada, velocidad, proa, objetivo, reposo, giro y los
dos porcentajes de estabilización.

1. Sube, baja y vuela en diagonal. Suelta cada dirección: el vector de velocidad debe
   conservar su rumbo mientras se acorta y la proa regresa a horizontal.
2. Vuela a la izquierda, luego solo en vertical. Al soltar, la proa debe volver a la
   izquierda. Repite a la derecha y prueba una nueva dirección durante la estabilización.
3. Prueba Shift con y sin dirección. Suelta el movimiento durante boost y compara
   la distancia de parada con Espacio. En `Hovering`, verifica velocidad y giro cero.
4. A la altura de la recarga, vuela a la derecha y suelta la dirección antes de tocar
   la barrera cian. El contacto debe aparecer en el panel sin reiniciar la ruta.

Para añadir una estación, registra su punto de llegada y sus puntos de despliegue en
`game/Assets/Overborne/DeveloperPlayground/Editor/PlaygroundBuilder.cs`, luego usa
**Overborne → Regenerar Developer Playground**. La regeneración reemplaza el trazado y los assets generados.
Los componentes de personaje, combate, puertas y almacenamiento viven en `game/Assets/Overborne/Gameplay/`.

## Modelos

Abre los `.blend` directamente en Blender 5.3. Los atlas de los cohetes voxel están empaquetados en sus archivos.

| Carpeta | Contenido |
| --- | --- |
| [`models/cohete/`](models/cohete/) | Cohete original y cuatro variantes voxel. Expedición sigue disponible en el visor histórico de Animaciones. |
| [`models/utilities/ship/`](models/utilities/ship/) | Cinco GIF de referencia del carguero. Prefab, mallas y módulos en [`Gameplay/Content/Nave/`](game/Assets/Overborne/Gameplay/Content/Nave/). |
| [`models/ambiente/`](models/ambiente/) | Naturaleza (rocas, asteroide y cristales), estructuras (columna, portal, plataforma y terreno) y chatarra (satélite). |
| [`models/personajes/`](models/personajes/) | [Piloto Rebelde](models/personajes/piloto_rebelde/) del Playground y `Persona.blend`, prototipo editable. |
| [`models/enemigos/`](models/enemigos/) | [Androides penitenciales](models/enemigos/androides_penitenciales/): seis enemigos voxel articulados en Blender y GLB. |

Para actualizar un modelo usado en Unity, exporta su geometría a FBX desde Blender (sin luces ni cámaras) y reemplaza el FBX correspondiente en `game/Assets/Overborne/Cohete/Modelos/` o `game/Assets/Overborne/Ambiente/Obstaculos/Modelos/`. Conserva el `.meta` y los nombres y jerarquía de las mallas. Si cambias la silueta, revisa los colliders del cohete o del prefab del obstáculo.

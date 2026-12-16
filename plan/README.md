# Overborne

## Juego

Abre `game/` desde Unity Hub con **Unity 6000.6.0f1**. En Unity, usa **Overborne → Campaña → Abrir** o abre [`Overborne_ChapterI.unity`](../game/Assets/Overborne/Escenas/Overborne_ChapterI.unity) y pulsa **Play**. Esta es la escena de entrada del build de campaña.

**Expedición continua de doce niveles.** Bel busca a su hermano Ren en una Tierra ocupada. Elige **Nueva partida**. Atraviesa el taller, comprueba la cápsula con **E** y busca la antena del barrio. Los subtítulos avanzan mientras juegas; **Enter** adelanta la línea. Pilota entre regiones siguiendo los corredores iluminados. **M** consulta tu ubicación y el recorrido; **M/Esc** vuelve. Si el vuelo te deja sin salida, pide un remolque con **J** cuando aparezca la opción.

En Linux x64, con el build local generado, ejecuta `./game/Builds/Linux/Overborne.x86_64`.
Consulta [guardado, instalación, pruebas y compilación](../game/Assets/Overborne/Chapter/ChapterI.md).

| Acción | Teclado y ratón | Mando |
| --- | --- | --- |
| Vuelo XY | WASD o flechas | Stick izquierdo |
| Boost (con dirección) | Shift | Gatillo derecho |
| Freno activo | Espacio | Gatillo izquierdo |
| Apuntado y pulso de la nave | Ratón: apunta en 360° · G o clic izquierdo: dispara | — |
| Exploración y combate | WASD/flechas: movimiento · Shift: correr · Espacio: saltar · E: interactuar · Mantén clic der.: apuntado 3D · Mantén clic izq. al apuntar: disparo continuo · Clic izq. sin apuntar: golpe | — |
| Curar a Bel, a pie o a bordo | H · reasignable en Configuración → Controles | — |
| Repostar / reparar | Terminal con la nave aterrizada en Vesper o Ader | — |
| Estacionar en un atraque cercano / desembarcar | E / E tras posarse | — |
| Mochila / baúl exterior, a pie | I o Tab / E junto a la compuerta de carga | — |
| Comercio, a pie | E junto a un comerciante | — |
| Retorno de vuelo / reaparición a pie | R | Start en vuelo |
| Mapa, pausa y navegación de menús | M, Esc; WASD/flechas y E/Enter | — |
| Zoom / centrar cámara | Rueda / C | Cruceta vertical / pulsar stick derecho |

Suelta la dirección para que la nave desacelere mientras vuelve a quedar horizontal.
Acércate a las luces del atraque y reduce la velocidad hasta que aparezca **[E] Estacionar**.
La nave frena, se nivela, despliega el tren y desciende. Cuando aparezca **[E] Desembarcar**, vuelve a pulsar E.
El perfil compartido de vuelo es `game/Assets/Overborne/Configuracion/NaveArcade.asset`.

Corre antes de saltar entre plataformas. Busca los indicadores cian para interactuar con **E**. En las defensas, mantente a 12 m del enlace y elimina a los atacantes. Al completar la zona, usa las pasarelas iluminadas para volver al muelle. El salvamento del muelle es opcional: si la mochila se llena, deposita materiales y vuelve por el resto.

La [escena A–B histórica](../game/Assets/Overborne/Escenas/Overborne.unity) sigue disponible en el editor para revisar la ruta original.

## Nave y mejoras

- En Vesper y Ader, deposita mineral, chatarra o consumibles en el baúl. En **Comprar**, elige un servicio por material o por CR. Cada mineral aporta hasta 10 de combustible; cada chatarra, hasta 5 de casco. Una cápsula aporta hasta 30 y un kit hasta 45. El último material se consume entero. En vuelo, un tanque vacío permite maniobrar al 30 % sin impulso.
- La cámara de vuelo es lateral, casi 2D. Al desembarcar recupera la inclinación 2.5D. Las barras segmentadas de vuelo muestran **escudo cian**, **integridad roja** y **combustible ámbar**. El escudo absorbe impactos antes del casco y vuelve a cargarse tras 5–3 segundos sin daño, según el reactor.
- El cañón sigue el ratón en el plano de vuelo, aunque la nave se mueva hacia otro lado. Al apuntar hacia el vientre del casco, la compuerta inferior se abre en **0,24 s**. Mantén pulsado **G** o **clic izquierdo** para disparar cuando termine.
- Aterriza en una estación con ingeniería, desembarca y abre **Comercio → Ingeniería**. Las mejoras se instalan al confirmar y consumen materiales del **baúl**. Aumentar un máximo conserva el valor actual.
- **A/D** cambia la pestaña principal; **Q/E** cambia entre **Nave** y **Bel**; **W/S** o **↑/↓** selecciona categoría. **R** alterna entre la configuración instalada y la vista previa del siguiente nivel cuando hay una variante visual. **Enter** abre y confirma la compra; **Esc** cancela o vuelve.
- **Propulsión**, **Reactor**, **Integridad**, **Carga** y **Armamento** tienen cinco niveles independientes. Bel tiene cinco niveles de **Armamento** y **Supervivencia**, y tres de **Expedición** (20, 25 y 30 casillas).

Consulta la [implementación y validación de la nave](../models/utilities/implementacion_nave.md) para ajustar costos, sustituir prefabs o ejecutar las pruebas.

## Mochila y baúl exterior

- **I o Tab**, a pie: abre o cierra la mochila. Usa **WASD** o las **flechas** para navegar y **E / Enter** para abrir el menú de un objeto o confirmar. **Esc** vuelve un paso o cierra el panel.
- **Mover:** desplaza la previsualización con las direcciones y gira con **R**. El contorno cian indica que el objeto cabe; el rojo indica una posición inválida. **E / Enter** coloca el objeto y **Esc** lo deja en su posición original.
- **Acumular y descartar:** los recursos iguales se apilan hasta su límite. Los datos de misión se registran aparte, incluso con la mochila llena.
- **E** junto a la compuerta lateral de la nave aterrizada abre el baúl. Desde el borde derecho de la mochila, pulsa **D / →** para pasar a la lista y **A / ←** para volver. Al almacenar, recuperar o descartar, ajusta la cantidad con **A/D** o elige la pila completa.
- En la lista del baúl, sube hasta **Gestión** y pulsa **E / Enter** para depositar materiales en bloque. El depósito deja los consumibles en la mochila. Las capacidades de mochila siguen siendo 4×5, 5×5 y 5×6. El guardado conserva ambos inventarios, su distribución y sus niveles.
- En la expedición, los suministros ocupan estantes, cubiertas y palés. Acércate para ver qué puedes recoger. El Playground conserva su presentación de prueba.

## Combate a pie

Mantén **clic derecho** para apuntar en **X, Y y Z** y mantén **clic izquierdo** para disparar continuamente hacia el cursor. Suelta el botón derecho para volver a la locomoción normal; una nueva pulsación de clic izquierdo ejecuta un golpe hacia el frente de Bel. Usa **WASD o las flechas** para moverte: sin apuntar, Bel gira hacia el movimiento; al apuntar, puede avanzar, retroceder o desplazarse de lado o en diagonal sin dejar de mirar al objetivo. También puede apuntar y disparar en salto.

La mira cian sigue el cursor y se expande brevemente al disparar. El apuntado toma el primer sólido visible o, si no hay ninguno, la profundidad de Bel. La mira se vuelve roja cuando el enemigo bajo el cursor está en la trayectoria del pulso y ámbar con una barra central si una cobertura se interpone. Una **X blanca** confirma daño; un **rombo ámbar** confirma un aturdimiento. Los colliders exclusivamente decorativos deben usar la capa `Ignore Raycast`.

La pistola tiene munición infinita, no requiere recarga y no ocupa espacio en la mochila. De T1 a T5, el daño sube de **10 a 28**, la velocidad pasa de **20 a 35 m/s** y los intervalos entre disparos son **1,20 / 1,05 / 0,90 / 0,75 / 0,60 s**. Cada mejora también cambia el color y los efectos del pulso.

Pulsa **H** para consumir un botiquín de la mochila si a Bel le falta vida. Durante la breve animación de curación se bloquean los ataques.

El asset [`Balance de combate`](../game/Assets/Overborne/Gameplay/Content/Balance%20de%20combate.asset) define costes, estadísticas, pulsos, multiplicadores y umbrales de peligro. Cada prefab Penitente define sus estadísticas y rangos disponibles en **Ground Enemy → Definition**. La salud máxima y el daño aplicado se redondean a puntos enteros; los umbrales de peligro usan el daño efectivo antes de redondear. El Arconte coordina a aliados cercanos: la pulsación marca la orden de ataque y su **+15 % de daño** deja de aplicarse fuera de alcance o al derrotar al Arconte.

| Penitente | Patrón |
| --- | --- |
| Vigía | Patrulla y dispara pulsos individuales cada 1,8 s a distancia de combate. |
| Incensario | Lanza una esfera cada 3 s que deja una zona temporal de daño. Cura a un aliado herido hasta 6 puntos en tres pulsos; ningún aliado puede recibir otra cura del Incensario durante 7 s. |
| Flagelante | Embiste con un látigo, encadena el otro y alterna la combinación con un barrido amplio. Queda expuesto brevemente al terminar. |
| Arconte | Alterna pulsos potentes y ráfagas de tres. Solo él puede ser Comandante; su halo se ilumina al dar órdenes. |
| Flotante | Cambia de altura y dispara un pulso rápido cada segundo. |
| Mártir Mecánico | Alterna un golpe pesado y una onda a ras de suelo. Al quedar al 25 % de vida, se sobrecarga y marca la zona antes de explotar si sigue vivo. |

El color de los ataques enemigos indica daño efectivo: **ámbar** bajo, **naranja** moderado, **rojo** alto y **magenta** extremo. Los rangos cambian estadísticas y blindaje sin alterar el patrón de ataque.

Al disparar, los enemigos a distancia anticipan el desplazamiento y la altura de Bel según el tiempo de vuelo del pulso. El rango mejora la predicción y reduce la dispersión. Cada pulso mantiene su trayectoria desde que sale, así que cambiar de rumbo o buscar cobertura permite esquivarlo. Ajusta el adelanto y la dispersión por tipo en **Ground Enemy → Definition → Aim**, y la pericia por rango en **Balance de combate → Ranks → Aim Skill**.

Los impactos acumulan poise según el daño del ataque. El umbral de cada rango en **Balance de combate → Ranks → Poise** se ajusta según el `NaturalPoiseThreshold` de cada prefab: 15 conserva el umbral de referencia. La acumulación empieza a bajar tras 0.75 s sin impactos. Solo al alcanzar el umbral se aturde al enemigo; después, la inmunidad bloquea la acumulación, pero no el daño a la salud.

## Comercio

- A pie, acércate hasta ver **[E] Comerciar**. El terminal de Vesper queda entre el atraque y la primera galería de carga. Kael tiene un prospector junto al dique, con otro catálogo.
- **Comprar/Vender** usa la mochila. Con **Enter** eliges cantidad y confirmas; **Esc** cancela o cierra. Los productos agotados no se reponen.
- Los **créditos (CR)** se guardan con la partida y no ocupan casillas. Puedes obtenerlos vendiendo o explorando la plataforma de órbita.

## Developer Playground

En Unity, abre **Overborne → Abrir Developer Playground** o la escena
[`Overborne_DeveloperPlayground.unity`](../game/Assets/Overborne/Escenas/Overborne_DeveloperPlayground.unity) y pulsa **Play**.
**F1** abre el panel de pruebas: teletransporte, vida y combustible, recursos, enemigos e IA, colliders, hitboxes, reinicios y telemetría.
En el editor, **F1 → Campaña → Probar nivel** entra directamente en cualquiera de los doce niveles con un archivo de prueba aislado. Dentro del Playground siguen vigentes los atajos históricos **Tab**, **F/T** y el pago de mejoras desde la mochila.
La escena queda fuera del perfil de campaña. Para ejecutarla como jugador independiente, inclúyela en un perfil separado con **Development Build**.

| Prueba | Controles |
| --- | --- |
| A pie | WASD o flechas, Shift para correr, Espacio para saltar, E para interactuar, Tab para la mochila |
| Combate | **F1 → Combate → T1–T5** cambia el nivel. Cierra F1, mantén ambos botones para probar el disparo continuo y suelta clic derecho para ocultar la mira y recuperar el golpe |
| Apuntado 3D | **Pista 3D · blancos quietos** despliega los seis enemigos sin IA. Apunta y dispara al Flotante elevado y al Vigía desde la plataforma alta; repite desde el suelo, en salto y detrás de la cobertura. Comprueba mira roja, bloqueo, X blanca y rombo ámbar. |
| Demo inicial | **Demo · Vigía / Flotante / Flagelante** vuelve a desplegar las tres unidades con IA. Usa **Enemigos** en F1 para aislar una variante, cambiar su rango o desplegar un grupo manualmente. |
| Poise y aturdimiento | Elige tipo y **Rango**, luego usa **Impacto de prueba** o **Ráfaga de 4 s** a la cadencia del arma. Activa **Reponer vida tras impactos de prueba** para observar varias ventanas de inmunidad en el mismo enemigo |
| Proyectiles y mando | **Pulso lento / rápido** compara Arconte y Flotante. **Escuadra con comandante** activa el Arconte R4: observa `+15 % mando` y usa **Derrotar** para ver cómo desaparece |
| Predicción enemiga | Activa **Hitboxes** con un tirador desplegado. Cruza su línea de visión de lado o en salto. El vector verde muestra el adelanto al momento del disparo y la línea naranja el rumbo final; ninguno debe seguirte después. Repite con rangos distintos y cambia de dirección al salir el pulso |
| Nave | **E** embarca. Usa **WASD**, **Shift** y **Espacio** para volar, y **E** cerca del atraque para aterrizar |
| Inventario | **F1 → Puesto de inventario** lleva a las esferas de recursos. Recoge, mueve y almacena recursos en el baúl; usa **Daño 35** y prueba **H** con un botiquín |
| Mantenimiento | **Preparar mantenimiento en vuelo** prepara daños, combustible bajo y consumibles para probar **F**, **T** y **H** |
| Baúl | **Carga −/+** en el panel F1 cambia el nivel de carga. **Reiniciar inventarios y muestras** vacía ambos inventarios, vuelve a mochila T1 y repone las muestras del Hangar |
| Comercio | **F1 → Puesto comercial** lleva al terminal del Hangar. En **Comercio**, usa **Reiniciar stock** para empezar con 250 CR. Compra los dos botiquines de una vez, véndelos y vuelve a **Comprar** para comprobar el agotamiento. **0 CR** y **Llenar mochila** preparan rechazos; **Preparar nave** deja combustible e integridad por reponer. **Cargar nave** recupera saldo, mochila, existencias y estadísticas de la última operación confirmada |
| Salida | **E** desde los mandos con la nave aterrizada y la salida libre; comprueba el cambio de cámara y HUD |
| Nave modular | **F1 → Nave modular** lleva a la galería T1–T5. En el bloque de herramientas de nave, elige un preset o combina categorías con `−` / `+` |
| Ingeniería | **F1 → Abrir Nave / Abrir Bel** lleva al terminal del Hangar. Usa **Materiales siguiente nivel** para la categoría de nave seleccionada en F1, o **Arma / Supervivencia / Mochila** para Bel. Alterna con **R**, cancela con **Esc** y confirma con **E / Enter**. **Guardar nave / Cargar nave** usa el guardado aislado del Playground |
| Prueba de vuelo y pulso | **Pilotar**, **F2** para telemetría. Vuela en un rumbo mientras apuntas en otro y dispara con **G** o **clic izquierdo**. Prueba apuntar al blanco desde arriba para abrir la compuerta inferior. El blanco está a la izquierda de las balizas, a unos 7 m de altura. **Impacto 25** prueba el escudo |

**Flujo rápido:** recoge mineral y un botiquín. Abre la mochila con **Tab**, mueve un recurso y guarda el mineral con **Almacenar**. Pasa al baúl y usa **Recuperar**.
En **Combate**, prueba disparar al moverte y saltar; usa **F1 → Estación actual** para repetir.
En **Animaciones**, abre el visor con **E**.

El Playground usa al **Piloto Rebelde** a pie y el nuevo carguero en el Hangar. En
**Enemigos** están los seis androides penitenciales; usa **F1** para desactivar la IA,
desplegar una unidad y elegir su rango. **Combate** empieza con Vigía, Flotante y Flagelante.
**Animaciones** permite revisar los clips del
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
| [`models/cohete/`](../models/cohete/) | Cohete original y cuatro variantes voxel. Expedición sigue disponible en el visor histórico de Animaciones. |
| [`models/utilities/ship/`](../models/utilities/ship/) | Cinco GIF de referencia del carguero. Prefab, mallas y módulos en [`Gameplay/Content/Nave/`](../game/Assets/Overborne/Gameplay/Content/Nave/). |
| [`models/ambiente/`](../models/ambiente/) | Naturaleza (rocas, asteroide y cristales), estructuras (columna, portal, plataforma y terreno) y chatarra (satélite). |
| [`models/personajes/`](../models/personajes/) | [Piloto Rebelde](../models/personajes/piloto_rebelde/) del Playground y `Persona.blend`, prototipo editable. |
| [`models/enemigos/`](../models/enemigos/) | [Androides penitenciales](../models/enemigos/androides_penitenciales/): seis enemigos voxel articulados en Blender y GLB. |

Para actualizar un modelo usado en Unity, exporta su geometría a FBX desde Blender (sin luces ni cámaras) y reemplaza el FBX correspondiente en `game/Assets/Overborne/Cohete/Modelos/` o `game/Assets/Overborne/Ambiente/Obstaculos/Modelos/`. Conserva el `.meta` y los nombres y jerarquía de las mallas. Si cambias la silueta, revisa los colliders del cohete o del prefab del obstáculo.

# Overborne · Expedición de Bel y Ren

## Jugador

En Linux x64 conserva juntos `Overborne.x86_64`, `UnityPlayer.so`, los demás archivos
del build y `Overborne_Data/`. Desde esa carpeta: `chmod +x Overborne.x86_64` y
`./Overborne.x86_64`. Teclado y ratón. Elige **Nueva partida** y explora hacia la
derecha. La radio y los diálogos avanzan sin detenerte; **Enter** adelanta una
línea y **Esc** abre la pausa. [Controles completos](../../../../plan/README.md).

**M** consulta la posición y el recorrido. Sigue las luces físicas para volar
entre regiones. La conexión ocurre al cruzar la salida y conserva combustible,
carga y mejoras. Ante una patrulla, apunta con el ratón, dispara con clic
izquierdo y cambia de rumbo al ver su línea de ataque. Cruza las barreras cuando
se apaguen. Los campos de escombros siempre hacen daño.
En los puertos, frena con Espacio sobre la zona cian a menos de cinco metros del
suelo, pulsa **E** para estacionar y vuelve a pulsar **E** para salir.

**R** devuelve la nave a la entrada de la zona conservando los recursos. Con
combustible o casco insuficientes, **J** solicita un remolque hasta la entrada.
A pie, **R** tras morir vuelve al punto seguro con vida restaurada. Una caída
al vacío activa ese retorno. Los enemigos derrotados permanecen derrotados; el
tiempo de defensa y la salud parcial de enemigos vivos se reinician al reintentar.

## Escenarios y economía

| Nivel | Tramo jugable |
|---|---|
| 01 · Lo que queda | Taller, receptor, embarque y despegue |
| 02 · Ascenso | Nubes, persecución y salida de la atmósfera |
| 03 · Vesper | Aproximación, atraque, comedor, puerto y radio |
| 04 · Restos de Kael | Cinturón orbital, dique minero y registro; auxilio opcional |
| 05 · Neral | Casas abandonadas y censo |
| 06 · Eryon | Defensa terrestre y escolta orbital de los transportes |
| 07 · Ecos de K-17 | Infiltración, interrogatorio y frecuencias |
| 08 · Umbral de Nox | Cruzar el bloqueo orbital |
| 09 · Ader | Liberar trabajadores y preparar la nave |
| 10 · La Ciudadela | Aproximación, detención, archivo central y escape |
| 11 · Última trayectoria | Huida, expulsión y último tramo de Bel |
| 12 · Donde empieza todo | Descenso y aterrizaje de Ren, señal, taller y foto |

Balance provisional: 90 unidades de combustible al iniciar. El consumo depende
del rumbo, empuje, impulso y reactor. Ayudar en Kael cuesta 8 y exige dejar al
menos 38. El remolque asegura un mínimo de 38 de tanque y 35 de casco.
No se exige comprar mejoras ni llevar objetos de misión.
En Vesper hay 24 chatarra, 8 componentes y 7 minerales. Deposítalos en el baúl:
la pistola T2 cuesta 10 chatarra y 4 minerales; refinar una unidad y reparar otra
deja 13 chatarra, 8 componentes y 2 minerales. Hay ingeniería en Vesper, Kael,
Neral, K-17 y Ader; servicios de tanque y casco en Vesper y Ader. Las recompensas de enemigo
aparecen en su punto de origen. El inventario conserva el sobrante en el mundo.
Los palés del muelle se desbloquean al completar Kael, Neral, Eryon, K-17 y Ader.
La ruta de mejoras usa T2 en Kael, T3 en Neral, T4 en K-17 y T5 en Ader.
Recoge el salvamento antes de partir hacia la región siguiente.

## Persistencia y desarrollo

`Application.persistentDataPath/overborne-campaign.json` (v6) y `.bak`. Escritura
temporal y sustitución atómica. Al continuar se valida la historia por orden y se
recupera la última copia válida si la principal falla. La migración v5 retoma la
última región alcanzada, incluso si Bel había regresado a un puerto anterior.
El archivo `chapter-one.json`
v4 de la antigua campaña de dos ecos se conserva por separado. El progreso no es
equivalente. No se importa el inventario de A–B o Playground. Configuración en
PlayerPrefs. Al completar la partida, **Continuar** muestra créditos.
En Linux la ruta habitual es `~/.config/unity3d/DefaultCompany/Overborne/`.
Si se avisó de corrupción y **Continuar** está habilitado, carga la copia válida.
Si ambas copias fallan, conserva los archivos antes de elegir **Nueva partida**.

- `ChapterSession` controla pantallas y carga aditiva asíncrona; `ChapterStory`
  valida y ejecuta los hitos consecutivos. `ChapterLocation` almacena etapas, diálogos,
  encuentros y cambios visibles. Los textos `PERSONAJE|línea` admiten una pista
  opcional por línea. El hito se guarda en el momento de la acción.
- `Editor/ChapterBuilder.cs`, `CampaignLevels.cs`, `ChapterLevels.cs`, `ChapterKit.cs`
  y `ChapterArt.cs` generan `Escenas/Overborne_ChapterI.unity` y los doce paisajes
  de `Escenas/Expedicion/`. Edita los
  constructores antes de regenerar. Conserva los IDs de hitos, encuentros y suministros.
  **Overborne → Campaña → Regenerar escena** actualiza la escena de entrada, los
  paisajes y el perfil de compilación.
- **Developer Playground → F1 → Campaña → Probar nivel**: elige 01–12.
  Siembra los hitos anteriores y escribe en la caché temporal, separado del jugador.
  El menú de producción y la escena de vuelo A–B usan sus entradas habituales.

## Reproducción de pruebas

Desde la raíz del repositorio, con el editor cerrado y sesión gráfica disponible:

```bash
UNITY="$HOME/Unity/Hub/Editor/6000.6.0f1/Editor/Unity"
mkdir -p /tmp/opencode
"$UNITY" -batchmode -quit -projectPath "$PWD/game" -executeMethod ChapterBuilder.Build -logFile /tmp/opencode/scene.log
"$UNITY" -batchmode -projectPath "$PWD/game" -executeMethod ShipValidation.Run -logFile /tmp/opencode/ship.log
"$UNITY" -batchmode -projectPath "$PWD/game" -executeMethod ChapterValidation.RunSlice -logFile /tmp/opencode/slice.log
"$UNITY" -batchmode -projectPath "$PWD/game" -executeMethod ChapterValidation.RunEntries -logFile /tmp/opencode/entries.log
"$UNITY" -batchmode -projectPath "$PWD/game" -executeMethod ChapterValidation.Run -logFile /tmp/opencode/route.log
"$UNITY" -batchmode -projectPath "$PWD/game" -executeMethod ChapterValidation.Run -overborne-high -logFile /tmp/opencode/high.log
"$UNITY" -batchmode -quit -projectPath "$PWD/game" -executeMethod ChapterValidation.BuildLinux -logFile /tmp/opencode/build.log
```

El build normal va a `game/Builds/Linux`. Si preparas una copia, excluye el
respaldo de Unity `Overborne_BackUpThisFolder_ButDontShipItWithYourGame/`.
Para pruebas fuera del editor añade `-overborne-development` al build y
especifica `OVERBORNE_BUILD_DIR` para separar el resultado. Ejecuta
el binario de desarrollo con `-overborne-smoke` y, para T5,
`-overborne-high`. La variable `OVERBORNE_QA_DIR` activa capturas RGB24 en ese recorrido.
Los runners usan archivos aislados en `Application.temporaryCachePath`. El slice
de Vesper genera dos zonas en memoria y prueba la recuperación de archivos corruptos.
`RunEntries` abre los doce inicios desde el Playground y prueba el bloqueo de
Nox con T2, T3 y T5. `Run` recorre la campaña con
vuelo, disparos de nave, atraques, saltos y ocho encuentros terrestres. Cada
encuentro usa proyectiles con la cadencia y el daño del nivel instalado. T1
simula los desplazamientos con el controlador y usa
botiquines recogidos en el mundo. La ruta de mejoras aproxima a Bel a los puntos
de interés, fuerza muertes y averías para comprobar los reintentos, y verifica
compras, vistas 3D y conexiones. En ambas rutas, la prueba apunta por
coordenadas, ejecuta pasos de movimiento en lote y acelera el tiempo. La duración
del recorrido automático no es la de una partida humana.

En el registro, `ChapterFight` resume cada encuentro, `ChapterFlight` indica
impactos y consumo, `ChapterBench` y `ChapterMemory` guardan las métricas y
`ChapterValidation: OK` confirma el final del recorrido. Consulta los
[resultados y límites de las pruebas](../../../../plan/Overborne_Plan_Maestro/control/matriz-pruebas.md).

## Procedencia y aceptación

La expedición reutiliza los modelos y animaciones de Bel, los Penitentes y el
carguero modular del proyecto. Los paisajes voxel son generados por
`ChapterArt.cs`; Ren, Sera y los secundarios usan figuras provisionales.
La música, el ambiente y la despresurización se sintetizan en `ChapterSound`;
`PlaygroundFactory` genera Corte, Pulso, Impacto y Servo. Los diálogos incluyen
subtítulos, sin voces grabadas.

Motor: **Jet engine startup**, [SamsterBirdies en Freesound (CC0)](https://freesound.org/people/SamsterBirdies/sounds/491407/).
La copia local lleva el nombre de la [redistribución de Pixabay](https://pixabay.com/sound-effects/jet-engine-startup-14537/),
bajo `freesound_community`, que figura en los créditos del juego. Se cotejó con la
previsualización pública original: correlación de audio 0,984 sobre seis segundos
alineados, y 26,36 s frente a 26,33 s de duración. Queda revisar los permisos y
avisos de redistribución de los demás recursos heredados con el equipo.

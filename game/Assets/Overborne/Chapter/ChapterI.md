# Overborne · Campaña de Bel y Ren

## Jugador

En Linux x64 conserva juntos `Overborne.x86_64`, `UnityPlayer.so`, los demás archivos
del build y `Overborne_Data/`. Desde esa carpeta: `chmod +x Overborne.x86_64` y
`./Overborne.x86_64`. Teclado y ratón. Elige **Nueva partida** y explora hacia la
derecha. Los textos esperan a que pulses **Enter/E**. **Esc** omite la secuencia
actual; en el juego abre la pausa. [Controles completos](../../../../README.md).

El mapa muestra los nombres descubiertos y el destino que acabas de desbloquear.
**M → A/D → Enter → Confirmar**. Puedes regresar por rutas ya abiertas hasta la
huida. Los arcos cian señalan el destino de vuelo. Antes hay que neutralizar las
patrullas: apunta con el ratón, dispara con clic izquierdo y cambia de rumbo al
ver su línea de ataque. Las franjas pulsantes crecen un segundo antes de hacer
daño. Cruza cuando se apaguen. Los campos de escombros siempre hacen daño.
En los puertos, frena con Espacio sobre la zona cian a menos de cinco metros del
suelo, pulsa **E** para estacionar y vuelve a pulsar **E** para salir.

**R** devuelve la nave a la entrada de la zona conservando los recursos. Con
combustible o casco insuficientes, **J** solicita un remolque hasta la entrada.
A pie, **R** tras morir vuelve al punto seguro con vida restaurada. Una caída
al vacío activa ese retorno. Los enemigos derrotados permanecen derrotados; el
tiempo de defensa y la salud parcial de enemigos vivos se reinician al reintentar.

## Escenarios y economía

| Nivel | Objetivo | Combustible al entrar desde el anterior |
|---|---|---:|
| 01 · Lo que queda | Taller, receptor y embarque | 0 |
| 02 · Sin mirar atrás | Persecución y tutorial de vuelo | 4 |
| 03 · Vesper | Comedor, puerto y radio | 6 |
| 04 · Restos de Kael | Dique minero y registro; auxilio opcional | 9 |
| 05 · Neral | Casas abandonadas y censo | 7 |
| 06 · Eryon | Defender la evacuación cerca de Sera | 8 |
| 07 · Ecos de K-17 | Interrogatorio y frecuencias | 8 |
| 08 · Umbral de Nox | Cruzar el bloqueo orbital | 9 |
| 09 · Ader | Abrir el túnel y preparar la nave | 7 |
| 10 · La Ciudadela | Detención, archivo central y regreso al hangar | 6 |
| 11 · Última trayectoria | Huida irreversible | 4 |
| 12 · Donde empieza todo | Señal de rescate, taller y foto | 0 |

Balance provisional: 90 al iniciar, 68 en saltos directos, 22 disponibles para
maniobras antes de servicios. Ayudar en Kael cuesta 8 y exige dejar al menos 38.
El remolque de emergencia asegura un mínimo de 38 de tanque y 35 de casco; el
salto más caro cuesta 19. No se exige comprar mejoras ni llevar objetos de misión.
En Vesper hay 24 chatarra, 8 componentes y 7 minerales. Deposítalos en el baúl:
la pistola T2 cuesta 10 chatarra y 4 minerales; refinar una unidad y reparar otra
deja 13 chatarra, 8 componentes y 2 minerales. Hay ingeniería en Vesper, Kael
y Ader; servicios de tanque y casco en Vesper y Ader. Las recompensas de enemigo
aparecen en su punto de origen. El inventario conserva el sobrante en el mundo.
Los palés del muelle se desbloquean al completar Kael, Neral, Eryon, K-17 y Ader.
Consulta la [ruta de mejoras T2–T5](../../../../Overborne_Plan_Maestro/control/economia.md).

## Persistencia y desarrollo

`Application.persistentDataPath/overborne-campaign.json` (v5) y `.bak`. Escritura
temporal y sustitución atómica. Al continuar se valida la historia por orden y se
recupera la última copia válida si la principal falla. El archivo `chapter-one.json`
v4 de la antigua campaña de dos ecos se conserva por separado. El progreso no es
equivalente. No se importa el inventario de A–B o Playground. Configuración en
PlayerPrefs. Al completar la partida, **Continuar** muestra créditos.
En Linux la ruta habitual es `~/.config/unity3d/DefaultCompany/Overborne/`.
Si se avisó de corrupción y **Continuar** está habilitado, carga la copia válida.
Si ambas copias fallan, conserva los archivos antes de elegir **Nueva partida**.

- `ChapterSession` controla las pantallas y los saltos; `ChapterStory` valida y
  ejecuta los hitos del grafo. `ChapterLocation` almacena etapas, diálogos,
  encuentros y cambios visibles. Los textos `PERSONAJE|línea` admiten una pista
  opcional por línea. La historia solo se registra tras completar u omitir el diálogo.
- `Editor/ChapterBuilder.cs`, `CampaignLevels.cs`, `ChapterLevels.cs`, `ChapterKit.cs`
  y `ChapterArt.cs` generan `Escenas/Overborne_ChapterI.unity`. Edita los
  constructores antes de regenerar. Conserva los IDs de hitos, encuentros y suministros.
  **Overborne → Campaña → Regenerar escena** sobrescribe la escena generada.
- **Developer Playground → F1 → Campaña → Probar nivel**: elige 01–12.
  Siembra los hitos anteriores y escribe en la caché temporal, separado del jugador.
  El menú de producción y la escena de vuelo A–B usan sus entradas habituales.

## Reproducción de pruebas

Desde la raíz del repositorio, con el editor cerrado y sesión gráfica disponible:

```bash
UNITY="$HOME/Unity/Hub/Editor/6000.6.0f1/Editor/Unity"
mkdir -p /tmp/opencode
"$UNITY" -batchmode -projectPath "$PWD/game" -executeMethod ShipValidation.Run -logFile /tmp/opencode/ship.log
"$UNITY" -batchmode -projectPath "$PWD/game" -executeMethod ChapterValidation.RunSlice -logFile /tmp/opencode/slice.log
"$UNITY" -batchmode -projectPath "$PWD/game" -executeMethod ChapterValidation.RunEntries -logFile /tmp/opencode/entries.log
"$UNITY" -batchmode -projectPath "$PWD/game" -executeMethod ChapterValidation.Run -logFile /tmp/opencode/route.log
"$UNITY" -batchmode -projectPath "$PWD/game" -executeMethod ChapterValidation.Run -overborne-high -logFile /tmp/opencode/high.log
"$UNITY" -batchmode -quit -projectPath "$PWD/game" -executeMethod ChapterValidation.BuildLinux -logFile /tmp/opencode/build.log
```

El build normal va a `game/Builds/Linux`. Para pruebas fuera del editor añade
`-overborne-development` al build y especifica `OVERBORNE_BUILD_DIR` para separar
el resultado. Ejecuta el binario de desarrollo con `-overborne-smoke` y, para T5,
`-overborne-high`. La variable `OVERBORNE_QA_DIR` activa capturas RGB24 en ese recorrido.
Los runners usan archivos aislados en `Application.temporaryCachePath`. El slice
de Vesper genera dos zonas en memoria y prueba la recuperación de archivos corruptos.
`RunEntries` abre los doce inicios desde el Playground y prueba el bloqueo de
Nox con T2, T3 y T5. `Run` recorre la campaña con
vuelo, disparos de nave, atraques, saltos y ocho encuentros terrestres. Cada
encuentro usa proyectiles con la cadencia y el daño del nivel instalado. T1
simula los desplazamientos con el controlador, omite los diálogos y usa
botiquines recogidos en el mundo. La ruta de mejoras aproxima a Bel a los puntos
de interés, avanza línea por línea, fuerza muertes y averías para comprobar los
reintentos, y verifica compras, vistas 3D y revisitas. En ambas rutas, la prueba apunta por
coordenadas, ejecuta pasos de movimiento en lote y acelera el tiempo. La duración
del recorrido automático no es la de una partida humana.

En el registro, `ChapterFight` resume cada encuentro, `ChapterFlight` indica
impactos y consumo, `ChapterBench` y `ChapterMemory` guardan las métricas y
`ChapterValidation: OK` confirma el final del recorrido. Consulta los
[resultados y límites de las pruebas](../../../../Overborne_Plan_Maestro/control/matriz-pruebas.md).

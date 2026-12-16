# Matriz de pruebas · Expedición Overborne

Unity 6000.6.0f1; Linux x86-64, Ryzen 5 4600H y Radeon Renoir. Escena principal:
`game/Assets/Overborne/Escenas/Overborne_ChapterI.unity`. Paisajes aditivos:
`game/Assets/Overborne/Escenas/Expedicion/`. [Comandos de reproducción](../../../game/Assets/Overborne/Chapter/ChapterI.md).
Verificación del 16 de diciembre de 2026. Los identificadores de ejecución
refieren a `/tmp/opencode/overborne-<id>.log`.

## Verificación final

| Ejecución | Resultado observado |
|---|---|
| `exp-final-scene` | Regeneración de la entrada y los doce paisajes aditivos. La campaña suma 55 hitos, 25 enemigos terrestres y 17 interceptores. |
| `exp-final-entries` | Doce entradas de desarrollo; muerte y Continuar desde una baliza en Vesper; migración v5 → v6 desde una revisita, con bajas parciales y con epílogo terminado. Nox → Ader aprobado también en T2, T3 y T5. |
| `exp-final-build` | Build Linux normal: 132.085.844 B generados en 22,28 s. La carpeta jugable `game/Builds/Linux/` ocupa 131.857.813 B tras apartar el respaldo de Unity. |
| `exp-final-dev` | Build Linux de desarrollo en `/tmp/opencode/Overborne-Dev/`: 220.792.062 B generados en 20,49 s. |
| `exp-final-t1` | Player de desarrollo, 1600×900: créditos tras 12 niveles y 55 hitos, con 17,1 de combustible, 49 tramos a pie y 2 botiquines. El recorrido duró 152,38 s en la prueba. |
| `exp-final-t5` | Player de desarrollo, 1280×720: créditos tras 12 niveles y 55 hitos. Salvamento e instalación T2–T5; remolque tras averías inducidas en Nox y Huida. Quedaron 34,2 de combustible; 20 tramos a pie, 0 botiquines y 123,72 s en la prueba. |

La maniobra de un segundo en Ascenso se probó con relojes de Update/FixedUpdate
a 30/50, 60/60 y 120/100 Hz: 4,25–4,34 m, 9,15–9,20 m/s y 1,37–1,38 de combustible.
Los tiempos de recorrido corresponden al reloj de la prueba: el piloto apunta
por coordenadas, agrupa movimientos y acelera el tiempo. No miden la duración
ni la proporción vuelo/tierra/interacciones de una partida humana.

### Smoke del build normal

Se inyectaron entradas de teclado y ratón a la ventana Linux, con un guardado
aislado para cada caso. Evidencia local en `/tmp/opencode/`:

| Caso | Resultado | Capturas y registro |
|---|---|---|
| `base` | Nueva partida, movimiento, interacción, menú y Continuar. El mapa responde sin cambiar el progreso ni la ubicación. Repetido con la carpeta de entrega limpia. | `overborne-window-t8vs5lge/` |
| `port` | Navegación con teclado, volumen, comercio e Ingeniería de la nave y de Bel; confirmación de una mejora. | `overborne-window-5wtr7iav/` |
| `fight` | Apuntado, disparo, salto y daño con teclado y ratón. | `overborne-window-_4381qoo/` |
| `finale` | Desde el checkpoint de Huida, D alinea la nave y E registra `huida.expulsion`. Tras volver al menú, Continuar mantiene el hito sin repetir la acción y recupera la línea de Ren. | `overborne-window-gj66g66y/` |

Se revisaron los montajes locales `overborne-exp-final-t1-montaje.jpg` y
`overborne-exp-final-t5-montaje.jpg`: pantalla de consulta, cambio de paleta
Tierra → Ciudadela → Tierra, expulsión, cápsula de Ren en descenso, llegada a
tierra y créditos con el mensaje del epílogo.

## Primera integración de la expedición

| Ejecución | Resultado observado |
|---|---|
| `exp-scene3` | Generó la entrada y doce paisajes aditivos. Ningún `TextMesh` en las trece escenas. |
| `exp-ship3` | Nave A–B y Playground: 14,6 m/s T1 y 27,2 m/s T5; atraque, inventario, blanco elevado, cobertura y dos auras sin apilar. |
| `exp-slice3` | Vesper → Kael con vuelo, depósito, mejora, stock, saldo y restauración del respaldo. |
| `exp-t1-3` | 12 etapas y 55 hitos hasta créditos. 48 saltos de prueba, 49 tramos a pie, 2 botiquines, 22,2 de combustible; sin muertes inducidas. |
| `exp-t5-3` | 12 etapas y 55 hitos con mejoras mediante salvamento real. Averías inducidas en Ascenso, Nox y Huida; 34,2 de combustible final. |
| `exp-entries3` | Detectó una migración incorrecta si el guardado anterior estaba a pie en un puerto ya recorrido. Se corrigió la identificación de la etapa de mayor avance. |

Estos recorridos preceden a las cuatro patrullas añadidas en las salidas de
Neral, K-17 y Ciudadela.

## Cobertura por sistema

| Área | Caso | Resultado esperado |
|---|---|---|
| Inputs | RMB+LMB, soltar RMB, abrir menú | disparo correcto, melee solo sin aim, no gameplay en UI |
| Locomoción | strafe atrás/diagonal y salto | orientación objetivo y animación local coherentes |
| IA | lateral, salto, objetivo inalcanzable | predicción limitada y fallback, proyectil no homing |
| Combate | pared entre cámara y muzzle | bloquea impacto, mira ámbar |
| Poise | daño repetido | stun al umbral, inmunidad, no bloqueo infinito |
| Nave | combustible 0, reposo, boost | emergencia sin boost, reposo no consume |
| Inventario | grid lleno, rotación, stack parcial | sin pérdida ni duplicación |
| Servicios | déficit parcial, costo insuficiente | operación limitada/atómica, sin sobrecobro |
| Ingeniería | preview, cancelación, max tier | estado intacto salvo confirmación válida |
| Mapa | M, direcciones, Enter, M/Esc | ubicación visible; sin cambio de etapa, combustible, posición ni progreso |
| Conexión | cruzar la salida, cargar paisaje y llegar en vuelo | una etapa visible, mismo piloto/nave y continuidad de reservas e inercia XY |
| Narrativa | desplazarse durante diálogo, adelantar línea, recargar | control activo y progreso registrado una vez |
| Desenlace | alinear, expulsar, pilotar hasta la reentrada; descenso con Ren | la cápsula requiere E, Bel conserva los mandos y Ren aterriza |
| Campaña | ruta mínima sin ayuda opcional | final alcanzable sin karma/grind obligatorio |
| Final | nave tier alto, éxito combate | cápsula única, Bel muere, Ren entrega datos |
| Epílogo | terminar y recargar | estado completado, créditos y menú correctos |
| Rendimiento | múltiples viajes, preview repetida | sin fuga evidente; métricas registradas |

## Rendimiento y límites

Muestras de 90 cuadros en el Player de desarrollo. Tiempos de cuadro de Unity
en ms (mediana / p95); las resoluciones difieren entre recorridos.

| Escena o interfaz | T1 · 1600×900 | T5 · 1280×720 |
|---|---:|---:|
| Tierra, combate | 6,24 / 9,65 | 3,99 / 5,35 |
| Vesper, a pie | 5,37 / 6,16 | 3,44 / 3,87 |
| Ingeniería | — | 4,36 / 8,61 |
| Ciudadela | 3,15 / 3,54 | 2,20 / 2,42 |
| Huida | 2,15 / 2,43 | 1,96 / 2,42 |

Al cerrar Ingeniería tras 2, 8 y 24 ciclos de vista previa, T5 dejó una
sola cámara, liberó las texturas y registró 134, 137 y 137 MiB asignados
por Unity. Al llegar al epílogo: 199 MiB en T1 y 206 MiB en T5, con una
sola cámara. Referencia previa a la expedición a 1280×720: `player9` →
`player12` bajó la mediana de Ingeniería de 8,12 a 4,17 ms y el p95 de
8,63 a 7,95 ms. Se conserva el límite de redibujo de 30 Hz.

Pendiente de revisión humana: ritmo de vuelo frente a exploración, orientación
sin señalizadores, dificultad por rango, encuadre, mezcla y conformidad artística.
URP en OpenGL Core puede mostrar `GPUResidentDrawer The current platform does not
support UnityEngine.Rendering.BatchBufferTarget`. En este equipo se usa la ruta
compatible; no se han medido tiempos directos de GPU.

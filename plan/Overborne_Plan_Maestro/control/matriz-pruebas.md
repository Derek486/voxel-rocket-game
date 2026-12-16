# Matriz mínima de pruebas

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
| Mapa | revisita, costo, bloqueo final | grafo coherente, costo único y final irreversible |
| Narrativa | skip, muerte, reload | flags equivalentes, sin recompensa duplicada |
| Campaña | ruta mínima sin ayuda opcional | final alcanzable sin karma/grind obligatorio |
| Final | nave tier alto, éxito combate | cápsula única, Bel muere, Ren entrega datos |
| Epílogo | terminar y recargar | estado completado, créditos y menú correctos |
| Rendimiento | múltiples viajes, preview repetida | sin fuga evidente; métricas registradas |

Añadir versión de Unity, equipo, fecha, escena, método, evidencia y resultado real a cada ejecución.

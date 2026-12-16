# Prompt 07 — Pilotaje y combate espacial

**Dependencias:** 01,03.

## Objetivo y tareas
Pulir vuelo XY, inercia, aceleración, boost, giro, desaceleración y autoalineado; reutilizar bindings existentes. Disparo espacial y colisiones con enemigos/obstáculos; escudo antes de casco, regen tras demora, reducción daño según configuración. Consumo por movimiento/boost/viaje configurado, cero al reposo/aterrizaje. Emergencia 30% sin boost a combustible cero; salida de situación imposible por checkpoint. No recarga manual ni reparación en vuelo. Definir transición de daños narrativos separada del estado normal y señales de HUD.

## Criterios de aceptación
- Control consistente entre tasas de frame/fixed update.
- Escudo no regenera durante daño; combustible nunca negativo.
- Cero combustible permite emergencia y recuperación sin softlock.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

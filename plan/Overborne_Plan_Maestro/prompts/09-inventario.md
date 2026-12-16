# Prompt 09 — Mochila y baúl exterior

**Dependencias:** 02,08.

## Objetivo y tareas
Completa grid 4×5/5×5/5×6 con tamaños, rotación, stacks, mover y popup. Transferencia con cantidades, atomicidad y sobrante; baúl de lista con 40–160 slots por tier, accesible desde exterior con nave aterrizada. Depósito de recursos y retirada auto-place. I abre mochila en tierra, R rota en contexto, E/Enter confirma, Esc retrocede. No pestañas de categorías, peso, hotbar, arma permanente en grid ni acceso durante vuelo. Migración al ampliar capacidad sin borrar objetos.

## Criterios de aceptación
- Rotación en borde, stack parcial, transferencia llena y cancelación sin pérdida.
- Guardado y recuperación exactos de posiciones y cantidades.
- Inputs exclusivos y baúl inaccesible en vuelo.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

# Prompt 11 — Mejoras modulares de nave y Bel

**Dependencias:** 09–10.

## Objetivo y tareas
Implementa/reutiliza cinco categorías T1–T5 independientes de nave, 25 módulos visuales mediante anchors y datos; núcleo fijo y tier promedio informativo. Bel arma única T1–T5 y mochila T1–T3; supervivencia solo si implementada/aprobada, sin inventar balance. Validar prerequisitos y costo antes de operación atómica del baúl. Guardar tiers y recalcular stats; definir explícitamente cómo cambia HP/combustible actual al aumentar máximo (sin curación gratuita no autorizada). Preview con instancia/cámara separada, modelo real, alternar actual/mejorado sin mutar partida. Integrar directamente en Ingeniería de terminal única: subtabs Nave/Bel, izquierda niveles, centro preview, derecha comparación/costo. No modal secundario.

## Criterios de aceptación
- Combinaciones mixtas de módulos conservan núcleo, anchors y estadísticas correctas.
- Preview no cambia estado ni consume recursos; cancelación limpia.
- Upgrade máximo/insuficiente bloqueado; compra exitosa persiste y actualiza visual/UI.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

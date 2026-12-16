# Prompt 32 — Rendimiento y estabilidad

**Dependencias:** 31.

## Objetivo y tareas
Medir build real en hardware objetivo (definir con usuario o documentar equipo de referencia). Perfilar CPU/GPU, memoria, GC, físicas, AI, render de voxels, partículas, preview y cargas de escena. Optimizar cuellos medidos mediante pooling, batching/instancing, culling y carga adecuada sin degradar estilo. Revisar suscripciones, objetos persistentes, escenas repetidas y memoria. No imponer FPS garantizado sin medir ni cambiar render pipeline por defecto.

## Criterios de aceptación
- Informe antes/después con configuración, escenario y métricas reales.
- Sin crecimiento anómalo tras ciclos de viaje/UI; regresión funcional pasada.
- Presupuesto y limitaciones de hardware explícitos.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

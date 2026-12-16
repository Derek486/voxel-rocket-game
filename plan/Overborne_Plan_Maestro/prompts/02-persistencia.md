# Prompt 02 — Guardado, checkpoints y recuperación

**Dependencias:** 01.

## Objetivo y tareas
Implementa o completa persistencia versionada de campaña: nodo/escena, objetivos y flags, inventario y baúl, créditos/stock, vida, casco, escudo, combustible, niveles de módulos, estado de escenas y checkpoints. Guarda IDs y estado, no estadísticas derivadas ni GameObjects. Escritura atómica, validación y manejo de archivo corrupto; migración si existe formato previo. Distingue datos persistentes de estado temporal. Define reintento de muerte y fallo de vuelo desde checkpoint consistente; evita duplicar recompensas o gasto tras reload. Continuar nunca debe saltar a una fase narrativa imposible.

## Criterios de aceptación
- Round trip de guardado y carga, migración o bloqueo informado.
- Muerte, reinicio y recarga no duplican recursos ni progreso.
- Partida corrupta no destruye copia recuperable; menú refleja disponibilidad real.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

# Prompt 02 — Guardado, checkpoints y recuperación

**Dependencias:** 01.

## Objetivo y tareas
Conserva persistencia versionada: etapa de la expedición, hitos, inventarios, economía, reservas, mejoras y checkpoints. Guarda IDs y estado, no estadísticas derivadas ni GameObjects. Escritura atómica, validación y copia recuperable. Migra la campaña anterior sin volver a ofrecer selección desde el mapa. Reanuda conexiones físicas interrumpidas y el estado de la cápsula sin repetir hitos.

## Criterios de aceptación
- Round trip de guardado y carga, migración o bloqueo informado.
- Muerte, reinicio y recarga no duplican recursos ni progreso.
- Partida corrupta no destruye copia recuperable; menú refleja disponibilidad real.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

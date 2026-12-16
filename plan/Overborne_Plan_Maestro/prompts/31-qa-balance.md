# Prompt 31 — QA de campaña, dificultad y economía

**Dependencias:** 17–30.

## Objetivo y tareas
Ejecutar recorrido completo de partida nueva a créditos y rutas alternativas antes de final. Probar tier inicial viable, jugador con mejoras altas, inventario lleno, combustible cero, muerte en cada checkpoint, stock agotado, inputs simultáneos, skip y corrupción de save. Medir tiempos reales, recursos mínimos, dificultad por rango y consumo; ajustar configuración con evidencia, no cambiar canon. Revisar responsabilidad social, continuidad de Ren y cápsula, y legibilidad de objetivos. Automatizar pruebas de invariantes y registrar bugs con severidad, pasos y evidencia.

## Criterios de aceptación
- Cero bloqueos críticos conocidos en ruta principal; resultados reales y pendientes.
- Progresión sin grind forzado ni recursos imposibles; prueba de final con tiers altos.
- Regresión de UI, persistencia y combate reproducible.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

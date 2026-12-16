# Prompt 03 — Menú, transiciones y cámaras

**Dependencias:** 01–02.

## Objetivo y tareas
Completa menú principal (Continuar, Nueva partida, Configuración, Créditos, Salir), pausa, carga y transición escena/nodo. Mantén estética industrial y teclado. Nueva partida requiere confirmación si sobrescribe. Ajustes básicos volumen, resolución/pantalla y sensibilidad si aplica; guardar preferencias por separado. Separa cámara de vuelo XY, exploración 3D y previews; devuelve control solo al terminar transición. Implementa abordaje/desembarque exterior sin interior explorable. Usa puntos de spawn seguros, fundidos discretos y carga asíncrona de escena cuando el sistema existente lo soporte.

## Criterios de aceptación
- Flujo menú→tierra→vuelo→aterrizaje→menú y continuar sin referencias obsoletas.
- Cancelar, pausar y navegar con teclado sin interacción de gameplay.
- La cámara correcta y el actor correcto quedan activos.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

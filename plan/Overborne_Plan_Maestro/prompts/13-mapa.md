# Prompt 13 — Mapa orbital y progresión de campaña

**Dependencias:** 02–03,07.

## Objetivo y tareas
Implementa mapa por nodos nombrados sin iconos de contenido. Ruta Tierra→Ascenso→Vesper→Kael/Neral→Eryon→K-17→Nox→Ader→Ciudadela→Huida→Tierra. Kael/Neral pueden tener enlaces laterales, pero sus pistas respetan orden narrativo y desbloqueos; validar grafo y no mostrar información prematura. Permite retroceder a nodos desbloqueados antes de salida irreversible; costos de viaje configurados y confirmados, no cobrar dos veces. Huida y epílogo son secuencia fija. Separar ubicación, escena y capítulo para soportar revisitas. Si hay mapa original en repo, usar su topología compatible y documentar diferencias.

## Criterios de aceptación
- Grafo conectado, rutas válidas y pistas en orden.
- Viaje/cancelación/recarga no duplican costos; no softlock por combustible.
- No regresar a ciudadela tras final ni saltar pasos narrativos.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

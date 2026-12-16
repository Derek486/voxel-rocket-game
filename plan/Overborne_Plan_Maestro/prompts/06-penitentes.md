# Prompt 06 — IA, rangos y combate enemigo

**Dependencias:** 04–05.

## Objetivo y tareas
Completa seis arquetipos y rangos del canon con configuración compartida. IA con percepción, patrulla, persecución, windup señalizado, ataque, recuperación y pérdida de objetivo; flying Sentinel con altura 3D. Puntería predictiva: resolver intercepción de proyectil a velocidad constante a partir de posición relativa y velocidad del objetivo (solución positiva válida), fallback directo si no existe; limita horizonte y aplica error por rango configurable. Fijar dirección al disparo, sin seguimiento posterior. Si hay gravedad, usar solución coherente con el proyectil real. Poise separado de HP, umbral, decay e inmunidad; no resetear windup/cooldown indiscriminadamente. Censer cura, Archon aura no acumulable, Martyr anticipa sobrecarga, Flagellant telegraph de dash. Colores por daño efectivo y chevrons por rango.

## Criterios de aceptación
- Casos objetivo quieto, lateral, salto, velocidad superior al proyectil y línea bloqueada.
- Cada tipo demostrable en Playground; no stun lock ni aura duplicada.
- Ataques evitables mediante cambios de dirección; validar sin precisión perfecta.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

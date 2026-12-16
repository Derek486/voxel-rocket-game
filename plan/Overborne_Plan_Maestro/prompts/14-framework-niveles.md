# Prompt 14 — Framework reutilizable de niveles

**Dependencias:** 01–13.

## Objetivo y tareas
Define plantilla con ruta de aproximación, muelle cuando corresponda, objetivos, encuentros, checkpoints y salida física. Usa eventos idempotentes con IDs estables y radio durante el juego. Carga y descarga los paisajes aditivos conservando la escena de sistemas y las mecánicas existentes.

## Criterios de aceptación
- Una etapa puede completarse, fallar y reiniciarse en su checkpoint; su salida exige pilotaje.
- Trigger repetido no duplica recompensa ni secuencia.
- Validación reporta objetivos imposibles y referencias faltantes.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

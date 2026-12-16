# Prompt 14 — Framework reutilizable de niveles

**Dependencias:** 01–13.

## Objetivo y tareas
Define plantilla de nivel con escena, spawn tierra/nave, objetivos, triggers idempotentes, encuentros, checkpoints, salida, diálogo/cinemática, estado de revisita y dependencias. Objetivos breves; eventos con IDs estables y condiciones verificables. Soporta combate, exploración, recoger clave, activar terminal, defensa por tiempo y salida sin scripts duplicados por escena. Usa prefab kit industrial/alienígena y validadores de referencias; streaming/escenas aditivas solo si arquitectura lo necesita. No crear editor complejo innecesario.

## Criterios de aceptación
- Escena plantilla puede completar, fallar, reiniciar y revisitar.
- Trigger repetido no duplica recompensa ni secuencia.
- Validación reporta objetivos imposibles y referencias faltantes.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

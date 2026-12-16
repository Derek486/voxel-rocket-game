# Prompt 04 — Movimiento y animación de Bel

**Dependencias:** 01,03.

## Objetivo y tareas
Pulir locomoción XZ, salto Y, colisiones, pendientes/escalones y cámara. Sin RMB orientar al vector de movimiento; con RMB orientar cuerpo/arma al objetivo mientras desplazamiento independiente. Usa componentes locales de velocidad para Blend Tree o equivalente: delante, atrás, strafe y diagonales, transiciones suaves, idle y salto. Evitar deslizamientos, giros bruscos, root motion incompatible y entrada residual tras UI. Mantener velocidad inicial mientras apunta salvo balance existente aprobado.

## Criterios de aceptación
- Ocho direcciones, saltos y apuntado sin restringir plano 3D.
- Animación coincide con avance/retroceso/strafe relativo al objetivo.
- No se mueve al operar menús; colisiones y aterrizaje reproducibles.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

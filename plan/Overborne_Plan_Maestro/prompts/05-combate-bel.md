# Prompt 05 — Combate terrestre y crosshair

**Dependencias:** 04.

## Objetivo y tareas
RMB mantener aim; LMB aim dispara, sin aim melee. Raycast de cámara selecciona punto válido XYZ, fallback plano a profundidad del actor; calcula vector desde muzzle, comprueba obstrucción y colisión real. Pistola infinita sin recarga, respetar cadencia y tiers. Melee con ventanas de impacto y no doble daño por collider. H usa botiquín solo si HP incompleta y disponible; bloquear en estados incompatibles. Crosshair angular cian pequeño, rojo objetivo válido, ámbar bloqueo, expansión visual, hitmarker blanco y stun ámbar por eventos confirmados. Sin autoaim ni dispersión añadida.

## Criterios de aceptación
- LMB no mezcla melee y tiro; RMB soltar restaura locomoción.
- Tiros a distintas alturas, pared cercana al cañón, cursor vacío y salto correctos.
- Hitmarker solo por impacto real; curación no duplica ni consume a vida llena.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

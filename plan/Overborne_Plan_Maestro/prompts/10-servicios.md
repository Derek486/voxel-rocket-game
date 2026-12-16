# Prompt 10 — Comercio, combustible y reparación

**Dependencias:** 07–09.

## Objetivo y tareas
Completa terminal de estación: Comprar/Vender, stock configurable y persistente, precios fijos, transacciones atómicas, cantidad y confirmación. Compra cabe en mochila; venta desde mochila sin equipo permanente ni narrativa. E abre servicio habilitado desde tierra; combustible y casco solo en estación con nave aterrizada, recursos del baúl. Refinar/reparar por materiales o créditos; limitar a déficit y no cobrar por exceso, definir redondeo visible. No temporizadores/minijuegos ni curas de casco en vuelo.

## Criterios de aceptación
- Compra/venta con stock, créditos o espacio insuficientes sin mutación parcial.
- Servicios respetan capacidad y costo mostrado; no consumo cuando no hay déficit.
- Estado persiste y solo aparecen servicios disponibles.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

# Seguimiento de implementación

Marcar únicamente tras verificar criterios de aceptación del prompt correspondiente.

- [x] 00–01 · Auditoría y fundamentos. Entrada de producción, A–B y Playground identificados; constructores y validador reutilizados. Ver [decisiones](decisiones.md).
- [x] 02 · Persistencia. Recuperación de la copia sana en el slice, salvamento sin duplicación en T1 y migración v5 → v6 desde revisita y epílogo. Muerte y Continuar desde baliza en `exp-final-entries`.
- [x] 03 · Flujo. Inicio, pausa, menú, confirmación de reemplazo y Continuar comprobados en las rutas y los smokes Linux.
- [ ] 04 · Bel. Movimiento en ocho direcciones y saltos comprobados; falta evaluación visual de mezcla de animaciones.
- [x] 05 · Combate de Bel. Exclusión de tiro/golpe, cobertura, blanco elevado, hitmarker, poise y curación en `ShipValidation`.
- [ ] 06 · Penitentes. Seis tipos, predicción y dos auras simultáneas cubiertos; falta calibrar esquiva a velocidad real y dispersión por rango.
- [x] 07 · Nave. Escudo, frenado, aterrizaje y emergencia probados; maniobra de Ascenso comprobada con tres pares de relojes de simulación.
- [x] 08–10 · Recursos, inventario y servicios. Sobrantes, stock, saldo, mochila llena, rotación, persistencia y transacciones comprobados.
- [x] 11 · Ingeniería. Mejoras mixtas, rechazo, cancelación, instalación con salvamento y recarga T2–T5.
- [ ] 12 · HUD e interfaz. Regresión de teclado aprobada y capturas revisadas a 1600×900 y 1280×720. Falta evaluación humana de legibilidad durante el vuelo y combate.
- [x] 13 · Mapa. Consulta sin alterar ubicación, posición, progreso ni combustible; salida mediante vuelo.
- [x] 14 · Marco de niveles. Constructor, hitos ordenados, checkpoints y conexión por escena aditiva.
- [ ] 15 · Narrativa. Hitos ejecutados sin bloquear controles. Falta revisión humana de continuidad, ritmo y tono.
- [x] 16 · Slice. Vesper → Kael con aterrizaje, ingeniería, prueba de mochila llena y recuperación de corrupción.
- [x] 17–19 · Tierra, Ascenso y Vesper. Captura, despegue, combate orbital, aproximación, aterrizaje y contacto con Sera en ruta.
- [x] 20–22 · Kael, Neral y Eryon. Auxilio aceptado/omitido, censo, defensa a pie y salida orbital de los transportes.
- [ ] 23–25 · K-17, Nox y Ader. Ambas rutas y las entradas de desarrollo aprobadas; Nox → Ader probado también en T2, T3 y T5. Falta repetir muerte y recarga desde las balizas de K-17 y Ader.
- [x] 26–28 · Ciudadela, Huida y Regreso. Rescate, carga del archivo, tramo final de Bel, descenso/aterrizaje y epílogo. Expulsión con E y Continuar comprobados en el build normal.
- [ ] 29–30 · Arte y audio. Procedencia documentada; secundarios provisionales, sin voces grabadas. Revisión humana y licencias pendientes.
- [ ] 31–32 · QA y rendimiento. Rutas T1/T5, 24 ciclos de vista previa y métricas del Player de desarrollo en la matriz. Falta partida humana para evaluar ritmo, proporciones y dificultad.
- [ ] 33 · Entrega. Build Linux local probado fuera del editor. Pendientes los permisos de recursos heredados y la firma humana de aceptación.

## Criterio final de salida
- [x] Partida nueva a créditos sin bloqueo en los recorridos automatizados finales T1 y T5 fuera del editor.
- [x] Guardado, muerte y reintento verificados en PlayMode.
- [x] [Controles documentados](../../README.md).
- [x] Doce niveles y arco narrativo jugable.
- [x] Build Linux probado fuera del editor (inicio, puerto, combate y expulsión).
- [ ] Licencias y créditos verificados.

La [matriz de pruebas](matriz-pruebas.md) distingue las ejecuciones automáticas
de la revisión humana. La proporción 55/35/10 es una meta de diseño, no un
porcentaje medido en una partida humana.

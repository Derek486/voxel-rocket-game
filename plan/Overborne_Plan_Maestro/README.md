# OVERBORNE — Plan maestro de implementación

Paquete de prompts Markdown para un agente de programación con acceso al repositorio Unity 6 de Overborne. No es código ni certifica el estado actual del proyecto. La prioridad es terminar un juego completo de 12 niveles reutilizando lo ya implementado.

## Diseño vigente: expedición continua

Las doce regiones forman un recorrido fijo. El jugador despega, vuela, atraviesa corredores y aterriza con los mandos existentes. Cumplir el objetivo y alcanzar la salida carga la región siguiente de forma asíncrona. El mapa indica posición y recorrido; no permite elegir destinos, viajar ni retroceder entre etapas. El consumo proviene del pilotaje.

La historia sucede en el escenario mediante acciones, animaciones, diálogo y radio sin tomar la cámara ni bloquear los mandos. Bel libera a Ren, expulsa su cápsula y mantiene el rumbo hasta el final. Ren controla el descenso y aterriza. La orientación usa el trazado, las siluetas y la iluminación; los textos de interacción aparecen solo en contexto. Presupuesto de diseño aproximado: **55 % vuelo, 35 % juego terrestre y 10 % comercio e interacciones**, sujeto a observación humana.

La carpeta Markdown es la fuente vigente. El ZIP original en `plan/` conserva el plan anterior como referencia histórica.

## Cómo usarlo
1. Ejecuta `prompts/00-auditoria.md` primero. Conserva su inventario y decisiones en el repositorio.
2. Adjunta `contexto/00-contrato.md` y `contexto/01-canon.md` a cada tarea; para niveles añade `contexto/02-guion.md`.
3. Ejecuta los prompts en el orden numérico. Cada archivo es una tarea independiente; el agente debe inspeccionar el código, implementar solo brechas, probar y documentar. No ejecutes en paralelo tareas que toquen las mismas escenas o sistemas.
4. Tras cada tarea, revisa resultados y realiza un commit separado. No avances si falla un criterio crítico. No sustituir assets definitivos sin autorización.
5. Los prompts de niveles reutilizan los sistemas comunes. Primero completa el vertical slice (03), luego los restantes. Los niveles 01 y 02 enseñan lo necesario antes de llegar a 03.
6. Usa `control/seguimiento.md` como lista de aceptación y `control/decisiones.md` para resolver contradicciones con el repositorio.

## Orden de ejecución
- 00–03: auditoría, fundamentos, persistencia, flujo de aplicación.
- 04–12: personaje, combate, enemigos, nave, recursos, inventario, servicios, ingeniería, UI.
- 13–16: mapa, construcción de niveles, narrativa y vertical slice.
- 17–28: campaña de doce niveles.
- 29–33: entorno y animación en juego, audio, QA, optimización y entrega.

## Alcance y límites
Se basa en las decisiones de diseño y el guion de 12 niveles de la conversación, no en una inspección del repositorio ni del mapa gráfico original. Los valores de balance, nombres nuevos y escenas concretas se documentan como propuestas cuando no están cerrados. No se incluyen archivos de Unity, modelos, audios ni ejecutables. El prompt 00 debe contrastar todo con el proyecto real. No introducir sistemas de RPG, karma, construcción interior, navegación interior de nave, ni multijugador.

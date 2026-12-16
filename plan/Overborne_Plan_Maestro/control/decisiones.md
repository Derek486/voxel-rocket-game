# Registro de decisiones y pendientes

| Tema | Estado de diseño | Acción |
|---|---|---|
| Tierra invadida por aliens | fijo | preservar |
| Bel muere y Ren regresa | fijo | preservar, no final alternativo |
| 12 niveles | expedición continua | salida pilotada, aproximación y aterrizaje |
| Mapa | solo lectura | ubicación y recorrido; sin enlaces seleccionables |
| Nombres Venn/Sera/Ader y edades | propuesta narrativa | revisar con autor si hay contradicción |
| Supervivencia de Bel | propuesta no cerrada | no inventar balance |
| Costos de materiales, drops, tiers | parte provisional | contrastar configuración y probar economía |
| Teclas vuelo/salto | no todas confirmadas | conservar Input Actions y documentar |
| Mantenimiento de nave | estación habilitada | escudo automático; H cura a Bel |
| Daño narrativo final | fijo | separar de éxito de gameplay |
| IA de Ren | acompañamiento ligero | evitar escolta frágil |
| Hardware/plataforma final | pendiente | medir y confirmar antes de publicar |
| Assets/voz/música | disponibilidad no verificada | inventario y licencias |

## Integración de la expedición

- **Escenas:** `game/Assets/Overborne/Escenas/Overborne_ChapterI.unity` conserva nave,
  piloto, UI y lógica de los objetivos. `Escenas/Expedicion/` contiene doce
  paisajes, cargados aditivamente por `ChapterSession`. La ruta A–B y el
  Playground mantienen sus entradas.
- **Paso físico:** se cruza el corredor después de satisfacer los objetivos;
  se conserva orientación e inercia XY, salvo el cambio de nave a cápsula.
  Se carga el paisaje de destino antes de guardar la conexión. Los gastos de
  vuelo proceden del motor, no de la apertura del mapa.
- **Guardado:** v6 conserva el archivo y respaldo de la campaña. v5 retoma la
  región máxima ya alcanzada y traduce los hitos de viaje acreditados. La
  partida v4 de dos ecos permanece separada.
- **Economía:** la ingeniería de campo reaprovecha el terminal en Neral y K-17,
  para que las mejoras opcionales sigan disponibles sin retroceder a Vesper.
- **Desenlace:** el daño al estabilizador bloquea el impulso en esa fase. Bel
  debe mantener los mandos antes y después de expulsar la cápsula; Ren usa el
  controlador XY para el descenso. El epílogo terrestre solo expone
  interacciones pertinentes.
- **Arte y audio:** capa atmosférica por altitud, arquitectura modular y
  progresión hacia el territorio ocupado. Figuras voxel provisionales,
  música sintetizada, voz opcional. El audio de motor coincide con el original
  CC0 de SamsterBirdies. Revisar presentación, mezcla y permisos de los demás
  recursos antes de distribuir. [Procedencia](../../../game/Assets/Overborne/Chapter/ChapterI.md#procedencia-y-aceptación).

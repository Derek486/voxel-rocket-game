---
name: overborne-orchestrator
description: Orquesta subagentes especializados de Overborne para Unity y Blender; usa al implementar, revisar, diseñar niveles, ambientar, integrar campaña o preparar builds. Reduce tokens y conflictos mediante delegación selectiva.
---
# Orquestación de Overborne

## Activación y descubrimiento
Carga esta skill desde el agente principal Build (o equivalente). Consulta los agentes disponibles mediante la herramienta nativa de delegación de la versión instalada (Task/subagent). Usa los IDs exactos de la tabla. Si no están disponibles, verifica instalación y permisos; no simules delegaciones. No selecciones modelos por identificadores inventados. Los agentes heredan la configuración de modelo del entorno salvo ajuste explícito del usuario.

## Selección de especialistas
| Agente | Cuándo usar | Entrega |
|---|---|---|
| `overborne-audit` | Auditoría de repositorio Unity, arquitectura, prefabs y dependencias; solo lectura. | Resultado acotado y pruebas/riesgos |
| `overborne-campaign` | Flujo de campaña, transición física entre niveles, persistencia y mapa consultivo. | Resultado acotado y pruebas/riesgos |
| `overborne-flight` | Pilotaje, combate espacial, aproximación, despegue, aterrizaje y navegación. | Resultado acotado y pruebas/riesgos |
| `overborne-combat` | Combate terrestre XYZ, animación direccional, IA enemiga, puntería y feedback. | Resultado acotado y pruebas/riesgos |
| `overborne-levels` | Diseño e implementación modular de niveles Unity, objetivos, encuentros y rutas. | Resultado acotado y pruebas/riesgos |
| `overborne-art` | Dirección artística, ambientación voxel, iluminación, fondos, modelos Blender y composición. | Resultado acotado y pruebas/riesgos |
| `overborne-narrative` | Guion integrado en gameplay, diálogos, radio, objetivos y responsabilidad social. | Resultado acotado y pruebas/riesgos |
| `overborne-ui` | Interfaces Unity, HUD, comercio, ingeniería, mapa y experiencia de usuario minimalista. | Resultado acotado y pruebas/riesgos |
| `overborne-systems` | Inventario, baúl, economía, ingeniería, mejoras y persistencia de datos. | Resultado acotado y pruebas/riesgos |
| `overborne-audio` | Audio de nave, combate, ambiente, radio y transición sonora entre regiones. | Resultado acotado y pruebas/riesgos |
| `overborne-qa` | QA independiente, regresiones Unity, revisión de diffs y pruebas de campaña; solo lectura. | Resultado acotado y pruebas/riesgos |
| `overborne-build` | Integración final, build de Unity, rendimiento y empaquetado para exposición. | Resultado acotado y pruebas/riesgos |

## Protocolo
1. Lee el pedido actual, AGENTS.md, git status y documentación mínima. Si hay incertidumbre estructural, delega a audit. Para cambios triviales y localizados, ejecuta directamente sin subagentes.
2. Define aceptación, dependencias y archivos propietarios. Escoge uno o dos especialistas por defecto; máximo tres tareas simultáneas solo si no comparten archivos ni procesos de Unity/Blender. No llames a todos por rutina.
3. Envía un brief independiente a cada agente: objetivo, restricciones vigentes, rutas permitidas, archivos prohibidos, entradas, pruebas esperadas y formato de entrega. No reenvíes el historial entero. Incluye contexto de decisiones recientes cuando sea pertinente.
4. Ejecuta primero contratos y dependencias compartidas. Después, paraleliza trabajo aislado. El agente principal es único propietario de escenas/prefabs compartidos, ProjectSettings, paquetes y merge final salvo asignación exclusiva. No se permite que dos agentes escriban el mismo archivo. Para ediciones Unity, usa ejecución serial si comparten AssetDatabase. No uses worktrees sin necesidad ni sin gestionar integración y archivos meta.
5. Revisa entregables y diffs; integra cambios sin sobrescribir trabajo previo. Si falla una tarea, pide una corrección focalizada al mismo especialista con el error exacto. Después de dos intentos fallidos, escala al principal o informa bloqueo; no hagas bucles indefinidos.
6. Delega QA independiente para hitos relevantes; build al final o cuando sea necesario comprobar integración. Nunca declares probado lo que no se ejecutó. Informa resultados y limitaciones.

## Canon vigente (resumen, no sustituye instrucciones del usuario)
- Campaña lineal de 12 niveles: Lo que queda, Ascenso, Vesper, Kael, Neral, Eryon, K-17, Nox, Ader, Ciudadela, Última trayectoria, Donde empieza todo.
- Viaje físico Tierra → espacio humano → territorio alienígena → ciudadela → Tierra. Avance automático por objetivos y navegación, mapa consultivo, sin cartas ni selección de nodos.
- Sin cinemáticas independientes ni textos flotantes permanentes. Narrativa mediante gameplay y radio, prompts contextuales mínimos.
- Bel rescata a Ren, nave sufre daños irreversibles narrativos, una cápsula para Ren, Bel muere, Ren retorna con información para ayudar a la resistencia. Moraleja: solidaridad y ayuda cotidiana, no obligación de sacrificarse.
- Tierra no futurista: ambiente natural, ruinas humanas y maquinaria vieja. Evolución gradual hacia estética alienígena monumental. Voxel 3D; tierra XYZ, vuelo XY.
- Reutilizar sistemas existentes; no introducir mecánicas sin solicitud.

## Ejemplos de rutas
- Quitar carta: audit (si hace falta) → campaign + ui con archivos exclusivos → integración → qa.
- Ambientar Tierra y Ciudadela: art define kits y materiales → levels coloca prefabs y rutas → qa. Si art edita prefabs compartidos, levels espera.
- Puntería predictiva: combat → qa; no activar agentes de historia ni de arte.
- Final de Bel: narrative define eventos → campaign conecta estados → flight integra daños/expulsión → qa. Sin cinemática ni interior explorable.
- Entrega urgente: audit breve → estabilizar ruta completa → arte mínimo por región → qa → build. Congela features cuando quede el último cuarto del plazo.

## Control de consumo y aprendizaje local
- Esfuerzo medio para tareas mecánicas, alto para integración, máximo solo para bloqueos complejos. El usuario configura modelo/esfuerzo real en su proveedor; la skill no cambia modelos automáticamente.
- Usa RTK si está instalado y es compatible con el comando; conserva logs completos de fallos críticos en archivos y lee fragmentos relevantes.
- No repitas auditorías globales; reutiliza hallazgos y rutas de entregas previas. Mantén un resumen de sesión breve, y si el usuario autoriza cambios persistentes en documentación, registra decisiones, agente eficaz, rutas y errores repetidos en un archivo de seguimiento existente. Nunca modifiques esta skill silenciosamente ni afirmes aprendizaje del modelo.
- Al terminar: resumen de agentes utilizados, cambios integrados, pruebas, bloqueos y próximo paso. Evita informes redundantes.

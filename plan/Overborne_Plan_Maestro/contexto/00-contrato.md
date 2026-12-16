# Contrato de ejecución para el agente

Actúa como desarrollador senior Unity 6. Trabaja sobre el repositorio existente, no generes otro proyecto. Antes de editar, localiza AGENTS.md/CLAUDE.md, convenciones, asmdefs, escenas, prefabs, ScriptableObjects, Input Actions, paquetes, render pipeline y pruebas. Respeta arquitectura y nombres existentes; evita reescrituras, dependencias nuevas injustificadas y sistemas duplicados.

## Procedimiento obligatorio de cada prompt
- Inspeccionar implementaciones existentes y describir brevemente qué se conserva, corrige o falta.
- Preparar un plan concreto por archivos y dependencias; ejecutar cambios mínimos coherentes.
- Mantener configuración de balance fuera de lógica cuando el proyecto lo permita. Separar datos, estado runtime, presentación y persistencia sin imponer DDD empresarial innecesario.
- Reutilizar modelos reales, GUID, referencias y prefabs. No editar binarios de escenas o assets a ciegas; evitar referencias rotas y cambios masivos no relacionados.
- Usar Input System existente; deshabilitar acciones incompatibles según contexto (menú, vuelo, exploración, diálogo, inventario).
- Añadir pruebas EditMode/PlayMode según corresponda y casos reproducibles en Developer Playground. No afirmar que las pruebas pasaron si Unity no pudo ejecutarse.
- Registrar archivos modificados, decisiones, instrucciones de prueba manual, resultados reales, limitaciones y siguientes pasos. No hacer commits ni publicar sin permiso.

## Prioridad de decisiones
Instrucciones explícitas recientes del usuario > este canon > código existente compatible > valores provisionales. Si el repositorio contradice un requisito, documentarlo y elegir la migración mínima; no inventar una mecánica para resolver una ambigüedad. Evitar cambios destructivos a partidas existentes; versionar migraciones cuando proceda.

## Calidad transversal
No referencias faltantes, errores de compilación ni excepciones repetidas; estados de UI mutuamente excluyentes, transiciones físicas y automáticas, persistencia idempotente, narrativa con control activo, pruebas de recarga de partida, accesibilidad de lectura y navegación por teclado. El mapa es consultivo, sin viaje ni selección de destinos. Evitar carteles explicativos, etiquetas flotantes y marcadores permanentes. No prometer calidad o cobertura no verificada.

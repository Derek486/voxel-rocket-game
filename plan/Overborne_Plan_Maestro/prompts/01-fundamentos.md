# Prompt 01 — Fundamentos de runtime y configuración

**Dependencias:** 00.

## Objetivo y tareas
Consolida bootstrap, ciclo de vida, servicios y registros existentes. Establece estados de juego (menú, terrestre, vuelo, mapa, interfaz, cinemática, pausa, transición) con dueño claro de inputs y cámara. Configura datos tipados para niveles, recursos, enemigos, nave y balance reutilizando ScriptableObjects si ya existen. Define IDs estables, validación de datos y dependencias explícitas; evitar singletons adicionales y acoplamiento por nombre de escena. Añade diagnósticos de configuración y hooks de prueba.

## Criterios de aceptación
- Entrada y salida de cada estado sin controles simultáneos ni fugas de suscripciones.
- Configuración faltante detectada con mensaje útil.
- Bootstrap repetible desde menú y Playground.

## Entrega
Aplicar `contexto/00-contrato.md` y el canon. Reportar cambios reales, pruebas ejecutadas y pendientes. Actualizar el seguimiento sin marcar como completado lo que no se verificó.

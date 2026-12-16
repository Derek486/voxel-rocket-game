# Overborne — OpenCode agent pack

[Jugar Overborne: instalación, controles y campaña](plan/README.md) · [Plan maestro](plan/Overborne_Plan_Maestro/README.md)

12 subagentes + skill de orquestación, sin dependencias externas.

## Instalación (Arch Linux)
Desde la raíz del repositorio Unity, inspecciona primero el ZIP y extrae sin sobrescribir archivos existentes:

```bash
unzip -l Overborne_OpenCode_Agents.zip
unzip -n Overborne_OpenCode_Agents.zip -d .
opencode --version
opencode
```

Se instalan `.opencode/agents/*.md` y `.opencode/skills/overborne-orchestrator/SKILL.md`. Reinicia OpenCode si no aparecen. En versiones antiguas consulta los directorios singulares `agent/` y `skill/` si la detección falla; no dupliques definiciones. Si ya existe un archivo con el mismo nombre, revisa y fusiona manualmente.

## Uso
En Build: `Carga la skill overborne-orchestrator. Audita y ejecuta el cambio solicitado usando únicamente los subagentes necesarios.` También puedes seleccionar/invocar un especialista con @ si tu versión lo permite. Para activación habitual, añade manualmente a tu AGENTS.md: `Para tareas de Overborne, carga overborne-orchestrator y sigue su protocolo de delegación.`

## Modelos y permisos
No se incluyen IDs de modelo ni opencode.json para no sobrescribir tu proveedor ni asumir la versión. Configura el modelo/esfuerzo en OpenCode. Comprueba que Build tenga permiso para invocar subagentes y cargar skills. Los roles de auditoría/QA son de solo lectura por instrucción, no por sandbox obligatorio; configura permisos de edición denegados según tu versión si necesitas enforcement.

## Verificación
Este paquete se valida estáticamente (YAML y ZIP), no se ha ejecutado dentro de tu instalación de OpenCode ni tu repositorio. La skill enseña selección y coordinación, no entrena modelos ni modifica pesos.

Documentación: https://opencode.ai/docs/agents/ y https://opencode.ai/docs/skills/ .

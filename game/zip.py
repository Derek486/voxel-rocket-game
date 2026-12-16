#!/usr/bin/env python3

import os
import sys
import argparse
import zipfile

from pathlib import Path
from collections import Counter

parser = argparse.ArgumentParser(
    description="Exportar código y arquitectura de Unity"
)

parser.add_argument(
    "project",
    nargs="?",
    default=".",
    help="Directorio del proyecto Unity"
)

parser.add_argument(
    "-o", "--output",
    help="Ruta del ZIP de salida"
)

parser.add_argument(
    "--full",
    action="store_true",
    help="Incluir escenas, prefabs y assets serializados"
)

args = parser.parse_args()

ROOT = Path(args.project).expanduser().resolve()

if not (ROOT / "Assets").is_dir():
    sys.exit("Error: no se encontró el directorio Assets.")

if not (ROOT / "ProjectSettings").is_dir():
    sys.exit("Error: no parece ser un proyecto Unity.")

OUTPUT = (
    Path(args.output).expanduser().resolve()
    if args.output
    else ROOT.parent / f"{ROOT.name}-source.zip"
)

EXCLUDED_DIRS = {
    "Library",
    "Temp",
    "Logs",
    "Obj",
    "obj",
    "bin",
    "Build",
    "Builds",
    "UserSettings",
    "MemoryCaptures",
    "Recordings",
    "node_modules",
    ".git",
    ".vs",
    ".idea",
    ".cache",
}

SOURCE_EXTENSIONS = {
    ".cs",
    ".asmdef",
    ".asmref",
    ".inputactions",
    ".uxml",
    ".uss",
    ".shader",
    ".shadergraph",
    ".hlsl",
    ".compute",
}

CONTEXT_EXTENSIONS = {
    ".unity",
    ".prefab",
    ".asset",
    ".anim",
    ".controller",
    ".overridecontroller",
}

IMPORTANT_FILES = {
    "Packages/manifest.json",
    "Packages/packages-lock.json",
    "ProjectSettings/ProjectVersion.txt",
    "ProjectSettings/ProjectSettings.asset",
    "ProjectSettings/EditorBuildSettings.asset",
    "ProjectSettings/TagManager.asset",
    "ProjectSettings/InputManager.asset",
    "ProjectSettings/TimeManager.asset",
    "ProjectSettings/PhysicsManager.asset",
    "ProjectSettings/Physics2DSettings.asset",
    "ProjectSettings/DynamicsManager.asset",
    "ProjectSettings/QualitySettings.asset",
    "ProjectSettings/GraphicsSettings.asset",
    "ProjectSettings/NavMeshAreas.asset",
    "README.md",
}

selected = set()
stats = Counter()


def is_text(file):
    try:
        with file.open("rb") as stream:
            sample = stream.read(8192)

        if b"\x00" in sample:
            return False

        sample.decode("utf-8")
        return True

    except (UnicodeError, OSError):
        return False


def include(file):
    if not file.is_file() or file.is_symlink():
        return

    if file == OUTPUT:
        return

    selected.add(file)

    # Conservar GUID y referencias de Unity
    meta = Path(str(file) + ".meta")

    if meta.is_file() and not meta.is_symlink():
        selected.add(meta)


# Código de Assets y paquetes locales
for directory in ("Assets", "Packages"):

    base = ROOT / directory

    if not base.exists():
        continue

    for current, dirs, files in os.walk(base):

        dirs[:] = sorted(
            d for d in dirs
            if d not in EXCLUDED_DIRS
            and not d.startswith(".")
        )

        for filename in files:

            file = Path(current) / filename
            ext = file.suffix.lower()

            if ext in SOURCE_EXTENSIONS:
                include(file)

            elif args.full and ext in CONTEXT_EXTENSIONS:
                if is_text(file):
                    include(file)

            elif filename in {
                "README.md",
                "package.json",
            }:
                include(file)


# Configuraciones importantes
for relative in IMPORTANT_FILES:
    file = ROOT / relative

    if file.is_file() and is_text(file):
        include(file)


# Crear ZIP
OUTPUT.parent.mkdir(parents=True, exist_ok=True)

with zipfile.ZipFile(
    OUTPUT,
    mode="w",
    compression=zipfile.ZIP_DEFLATED,
    compresslevel=6,
    allowZip64=True,
) as archive:

    for file in sorted(selected):

        relative = file.relative_to(ROOT)

        archive.write(file, relative.as_posix())

        stats[file.suffix.lower()] += 1

        print(f"  + {relative}")


# Resumen
size = OUTPUT.stat().st_size / (1024 * 1024)

print("\n" + "=" * 55)
print("EXPORTACION UNITY COMPLETADA")
print("=" * 55)

print(f"Proyecto:  {ROOT.name}")
print(f"Archivo:   {OUTPUT}")
print(f"Archivos:  {len(selected)}")
print(f"Tamaño:    {size:.2f} MiB")

print("\nContenido:")

for extension, count in stats.most_common():
    print(f"  {extension:20} {count:5}")

print("=" * 55)

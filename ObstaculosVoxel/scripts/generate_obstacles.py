"""Run with: blender -b --python scripts/generate_obstacles.py

Editable Blender sources live beside my-project, never inside Unity Assets.
Voxel occupancy is shared by the visible mesh and exact merged-box colliders.
Coordinates in the manifest are Unity metres: X right, Y up, Z depth.
"""
import json
import math
import shutil
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
UNITY = ROOT.parent / "my-project/Assets/CoheteVoxel/Route/BlenderObstacles"
CELL = 0.5
PALETTE = {
    "VX_Ob_Basalt": [0.16, 0.22, 0.29, 1],
    "VX_Ob_Stone": [0.32, 0.42, 0.48, 1],
    "VX_Ob_Dust": [0.55, 0.63, 0.65, 1],
    "VX_Ob_Ore": [0.12, 0.73, 0.80, 1],
    "VX_Ob_Metal": [0.10, 0.15, 0.21, 1],
    "VX_Ob_Orange": [1.0, 0.31, 0.06, 1],
    "VX_Ob_Ivory": [0.83, 0.87, 0.79, 1],
    "VX_Ob_Crystal": [0.55, 0.28, 0.86, 1],
    "VX_Ob_Solar": [0.08, 0.30, 0.51, 1],
}
NAMES = list(PALETTE)


def blender_point(point):
    x, y, z = point
    return (x, -z, y)


def box(cells, center, size, material):
    """Fill aligned half-metre cells; integer ranges avoid floating point seams."""
    counts = [max(1, round(length / CELL)) for length in size]
    # Quantize the origin, not both ends: banker's rounding can erase thin parts.
    lo = [math.floor(center[i] / CELL - counts[i] / 2 + 0.5) for i in range(3)]
    hi = [lo[i] + counts[i] for i in range(3)]
    for x in range(lo[0], hi[0]):
        for y in range(lo[1], hi[1]):
            for z in range(lo[2], hi[2]):
                cells[x, y, z] = material


def build_cells(kind):
    cells = {}
    if kind == "Roca_Estratificada":
        box(cells, (0, -2, 0), (8, 2, 6), "VX_Ob_Basalt")
        box(cells, (-0.5, -0.5, 0), (7, 1, 5), "VX_Ob_Dust")
        box(cells, (-1, 1, 0), (5, 2, 4), "VX_Ob_Stone")
        box(cells, (-1.5, 2.5, 0), (3, 1, 3), "VX_Ob_Dust")
        box(cells, (3.5, -1, 0), (2, 2, 3), "VX_Ob_Stone")
        box(cells, (-2, 0.5, -2.25), (1, 1, 0.5), "VX_Ob_Ore")
    elif kind == "Asteroide_Mineral":
        for x in range(-8, 8):
            for y in range(-7, 7):
                for z in range(-6, 6):
                    radius = ((x + 0.5) / 8) ** 2 + ((y + 0.5) / 7) ** 2 + ((z + 0.5) / 6) ** 2
                    # Low-frequency asymmetry gives a deliberate chipped voxel silhouette.
                    if radius < 0.91 + 0.10 * math.sin(x * 0.9 + y * 0.5):
                        h = (x * 31 + y * 17 + z * 7) % 23
                        cells[x, y, z] = "VX_Ob_Ore" if h < 3 else ("VX_Ob_Stone" if h < 11 else "VX_Ob_Basalt")
        for key in list(cells):
            if key[0] > 3 and key[1] > 2 and key[2] < -1:
                del cells[key]
    elif kind == "Columna_Fragmentada":
        box(cells, (0, -3.5, 0), (6, 2, 5), "VX_Ob_Basalt")
        box(cells, (-0.5, -1.5, 0), (4, 2, 4), "VX_Ob_Stone")
        box(cells, (0, 0.5, 0), (3, 2, 3), "VX_Ob_Dust")
        box(cells, (-0.5, 2.25, 0), (4, 1.5, 4), "VX_Ob_Metal")
        box(cells, (-0.5, 3.25, 0), (3, 0.5, 3), "VX_Ob_Orange")
        box(cells, (-1.5, 4, 0), (1, 1, 2), "VX_Ob_Stone")
    elif kind == "Portal_Ascenso":
        # Frame in XZ plane: open vertically, with a 20 x 6 metre clear aperture.
        for side in (-1, 1):
            box(cells, (side * 12, 0, 0), (4, 3, 10), "VX_Ob_Metal")
            box(cells, (side * 12, 0, -5.25), (4, 2, 0.5), "VX_Ob_Ivory")
            for stripe in (-1, 1):
                box(cells, (side * 12 + stripe, 0, -5.75), (0.5, 2, 0.5), "VX_Ob_Orange")
            box(cells, (0, 0, side * 4), (20, 2, 2), "VX_Ob_Stone")
            box(cells, (0, 1.25, side * 4), (18, 0.5, 1), "VX_Ob_Ore")
    elif kind == "Satelite_Chatarra":
        box(cells, (0, 0, 0), (3, 3, 3), "VX_Ob_Ivory")
        box(cells, (0, -0.5, -1.75), (2, 1, 0.5), "VX_Ob_Metal")
        box(cells, (0, 1.75, 0), (2, 0.5, 2), "VX_Ob_Orange")
        box(cells, (0, 2.5, 0), (0.5, 1, 0.5), "VX_Ob_Metal")
        for side in (-1, 1):
            box(cells, (side * 2, 0, 0), (1, 0.5, 0.5), "VX_Ob_Metal")
            box(cells, (side * 3.5, 0, 0), (2, 4, 0.5), "VX_Ob_Solar")
            for y in (-1.5, -0.5, 0.5, 1.5):
                box(cells, (side * 3.5, y, -0.5), (2, 0.5, 0.5), "VX_Ob_Metal")
    elif kind == "Cristales_Voxel":
        box(cells, (0, -2.5, 0), (7, 1, 5), "VX_Ob_Basalt")
        for x, z, height in ((-2, 0, 4), (0, 0.5, 7), (2, -0.5, 5)):
            box(cells, (x, height / 2 - 2, z), (1.5, height, 1.5), "VX_Ob_Crystal")
            box(cells, (x, height - 1.75, z), (0.5, 0.5, 0.5), "VX_Ob_Ore")
            box(cells, (x, height / 2 - 2, z - 1), (0.5, height - 1, 0.5), "VX_Ob_Dust")
    else:
        raise ValueError(kind)
    return cells


def merged_colliders(cells):
    """Partition occupied voxels exactly into non-overlapping solid boxes."""
    remaining = set(cells)
    boxes = []
    covered = 0
    while remaining:
        x, y, z = min(remaining)
        width = 1
        while (x + width, y, z) in remaining:
            width += 1
        depth = 1
        while all((xx, y, z + depth) in remaining for xx in range(x, x + width)):
            depth += 1
        height = 1
        while all((xx, y + height, zz) in remaining for xx in range(x, x + width) for zz in range(z, z + depth)):
            height += 1
        for xx in range(x, x + width):
            for yy in range(y, y + height):
                for zz in range(z, z + depth):
                    remaining.remove((xx, yy, zz))
        covered += width * height * depth
        boxes.append({"center": {"x": (x + width / 2) * CELL, "y": (y + height / 2) * CELL, "z": (z + depth / 2) * CELL},
                      "size": {"x": width * CELL, "y": height * CELL, "z": depth * CELL}})
    assert covered == len(cells)
    return boxes


def mesh_from_cells(cells, name, materials):
    # Faces defined in design coordinates, converted by a proper rotation to Blender Z-up.
    directions = [((1, 0, 0), [(1, 0, 0), (1, 1, 0), (1, 1, 1), (1, 0, 1)]),
                  ((-1, 0, 0), [(0, 0, 1), (0, 1, 1), (0, 1, 0), (0, 0, 0)]),
                  ((0, 1, 0), [(0, 1, 1), (1, 1, 1), (1, 1, 0), (0, 1, 0)]),
                  ((0, -1, 0), [(0, 0, 0), (1, 0, 0), (1, 0, 1), (0, 0, 1)]),
                  ((0, 0, 1), [(1, 0, 1), (1, 1, 1), (0, 1, 1), (0, 0, 1)]),
                  ((0, 0, -1), [(0, 0, 0), (0, 1, 0), (1, 1, 0), (1, 0, 0)])]
    vertices, faces, indices = [], [], []
    for (x, y, z), material in sorted(cells.items()):
        for (dx, dy, dz), corners in directions:
            if (x + dx, y + dy, z + dz) in cells:
                continue
            start = len(vertices)
            vertices.extend(blender_point(((x + a) * CELL, (y + b) * CELL, (z + c) * CELL)) for a, b, c in corners)
            faces.append(tuple(range(start, start + 4)))
            indices.append(NAMES.index(material))
    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    for material in materials:
        mesh.materials.append(material)
    for polygon, index in zip(mesh.polygons, indices):
        polygon.material_index = index
        polygon.use_smooth = False
    return obj


def look_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def setup_preview(obj, image):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 24
    scene.render.resolution_x = 960
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    if scene.world is None:
        scene.world = bpy.data.worlds.new("Voxel_World")
    scene.world.color = (0.12, 0.12, 0.12)
    scene.view_settings.view_transform = 'AgX'
    largest = max(obj.dimensions)
    center = sum((obj.matrix_world @ Vector(corner) for corner in obj.bound_box), Vector()) / 8
    bpy.ops.object.camera_add(location=center + Vector((largest * 1.15, -largest * 1.55, largest * 1.1)))
    camera = bpy.context.object
    camera.name = "Preview_Camera"
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = largest * 1.65
    look_at(camera, center)
    scene.camera = camera
    for name, offset, energy, size in (("Key", (0.4, -0.8, 1.5), 1600, 8), ("Fill", (-1, -0.1, 0.6), 1000, 6), ("Rim", (0.4, 1, 1), 1800, 5)):
        bpy.ops.object.light_add(type='AREA', location=center + Vector(offset) * largest)
        light = bpy.context.object
        light.name = name
        light.data.energy = energy * (largest / 6) ** 2
        light.data.shape = 'DISK'
        light.data.size = size * largest / 6
        look_at(light, center)
    scene.render.filepath = str(image)


def main():
    for directory in (ROOT / 'Models', ROOT / 'renders', UNITY / 'Models'):
        directory.mkdir(parents=True, exist_ok=True)
    models = []
    kinds = ["Roca_Estratificada", "Asteroide_Mineral", "Columna_Fragmentada", "Portal_Ascenso", "Satelite_Chatarra", "Cristales_Voxel"]
    for kind in kinds:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system = 'METRIC'
        materials = []
        for name, color in PALETTE.items():
            mat = bpy.data.materials.new(name)
            mat.diffuse_color = color
            mat.use_nodes = True
            shader = mat.node_tree.nodes.get("Principled BSDF")
            shader.inputs['Base Color'].default_value = color
            shader.inputs['Roughness'].default_value = 0.85
            if name in ('VX_Ob_Ore', 'VX_Ob_Crystal'):
                shader.inputs['Emission Color'].default_value = color
                shader.inputs['Emission Strength'].default_value = 0.15
            materials.append(mat)
        cells = build_cells(kind)
        obj = mesh_from_cells(cells, kind, materials)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.context.view_layer.update()
        fbx = ROOT / 'Models' / (kind + '.fbx')
        bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, object_types={'MESH'},
                                 axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
                                 add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE')
        shutil.copy2(fbx, UNITY / 'Models' / fbx.name)
        bounds_min = [min(key[i] for key in cells) * CELL for i in range(3)]
        bounds_max = [(max(key[i] for key in cells) + 1) * CELL for i in range(3)]
        collision_boxes = merged_colliders(cells)
        # The Unity FBX importer changes handedness: (-Blender X, Blender Z, -Blender Y).
        # Match that convention in metadata rather than adding negative scales to prefabs.
        for collision_box in collision_boxes:
            collision_box['center']['x'] *= -1
        center = [(a + b) / 2 for a, b in zip(bounds_min, bounds_max)]
        center[0] *= -1
        entry = {"id": kind, "assetPath": str((UNITY / 'Models' / fbx.name).relative_to(ROOT.parent / 'my-project')),
                 "voxelCount": len(cells), "vertices": len(obj.data.vertices), "triangles": len(obj.data.polygons) * 2,
                 "boundsCenter": dict(zip('xyz', center)),
                 "boundsSize": dict(zip('xyz', [b - a for a, b in zip(bounds_min, bounds_max)])),
                 "boxes": collision_boxes}
        setup_preview(obj, ROOT / 'renders' / (kind + '.png'))
        bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'Models' / (kind + '.blend')))
        bpy.ops.render.render(write_still=True)
        models.append(entry)
        print(f"VOXEL_OBSTACLE_OK {kind}: {len(cells)} cells, {len(entry['boxes'])} exact collision boxes", flush=True)
    manifest = {"revision": "blender-vertical-v1", "cellSize": CELL, "coordinateSystem": "Unity X-right Y-up Z-depth, metres",
                "palette": [{"name": name, "rgba": color} for name, color in PALETTE.items()], "models": models}
    text = json.dumps(manifest, indent=2)
    (ROOT / 'manifest.json').write_text(text)
    (UNITY / 'manifest.json').write_text(text)
    print("VOXEL_OBSTACLES_GENERATED: 6 Blender sources, 6 FBX exports, occupancy colliders verified.", flush=True)


if __name__ == '__main__':
    main()

"""Native Blender validation of editable sources, FBX round trips and collider partitions."""
import json
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]


def unity_bounds(objects):
    points = []
    for obj in objects:
        for corner in obj.bound_box:
            x, y, z = obj.matrix_world @ Vector(corner)
            points.append((-x, z, -y))
    low = [min(point[i] for point in points) for i in range(3)]
    high = [max(point[i] for point in points) for i in range(3)]
    return {"center": [(a + b) / 2 for a, b in zip(low, high)], "size": [b - a for a, b in zip(low, high)]}


def check_bounds(actual, model):
    for key, expected in (("center", model['boundsCenter']), ("size", model['boundsSize'])):
        assert max(abs(a - expected[axis]) for a, axis in zip(actual[key], 'xyz')) < 0.001, (model['id'], key, actual, expected)


def main():
    manifest = json.loads((ROOT / 'manifest.json').read_text())
    report = {"status": "PASS", "models": [], "checks": []}
    for model in manifest['models']:
        bpy.ops.wm.open_mainfile(filepath=str(ROOT / 'Models' / (model['id'] + '.blend')))
        meshes = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']
        assert len(meshes) == 1
        bpy.context.view_layer.update()
        check_bounds(unity_bounds(meshes), model)
        assert sum(len(obj.data.vertices) for obj in meshes) == model['vertices']
        assert all(not polygon.use_smooth for obj in meshes for polygon in obj.data.polygons)
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(ROOT / 'Models' / (model['id'] + '.fbx')))
        bpy.context.view_layer.update()
        meshes = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']
        check_bounds(unity_bounds(meshes), model)
        boxes = model['boxes']
        total_volume = sum(box['size']['x'] * box['size']['y'] * box['size']['z'] for box in boxes)
        assert abs(total_volume - model['voxelCount'] * manifest['cellSize'] ** 3) < 0.00001
        for i, box in enumerate(boxes):
            for other in boxes[i + 1:]:
                # Interior intersections would double-count occupied volume.
                overlap = all(abs(box['center'][axis] - other['center'][axis]) < (box['size'][axis] + other['size'][axis]) / 2 - 0.00001 for axis in 'xyz')
                assert not overlap, (model['id'], i)
        report['models'].append({"id": model['id'], "triangles": model['triangles'], "boxes": len(boxes), "bounds": unity_bounds(meshes)})
    report['checks'] = ["6 editable Blender sources", "6 FBX export/import round trips with metre bounds and axes preserved",
                        "flat shading and expected vertex counts", "collider volume equals occupied voxel volume", "no overlapping collider interiors"]
    (ROOT / 'blender_validation.json').write_text(json.dumps(report, indent=2))
    print("BLENDER_OBSTACLE_VALIDATION_PASS: 6 models, source/FBX bounds and exact collider partitions.")


if __name__ == '__main__':
    main()

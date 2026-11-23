"""Blender-only round-trip validation of exported assets (no third-party libs)."""
import bpy, json, struct, math, argparse, sys
from pathlib import Path
from mathutils import Vector
parser=argparse.ArgumentParser(); parser.add_argument('--root',default=str(Path(__file__).resolve().parents[1]))
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
ROOT=Path(args.root).resolve()
expected=json.loads((ROOT/'geometry_report.json').read_text())
results={}
for ext in ('fbx','glb'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    path=ROOT/('CoheteVoxel.'+ext)
    if ext=='fbx': bpy.ops.import_scene.fbx(filepath=str(path))
    else: bpy.ops.import_scene.gltf(filepath=str(path))
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert len(meshes)==len(expected['components']), (ext,'component count',len(meshes))
    assert {o.name for o in meshes}==set(expected['components']), (ext,'names')
    assert not any(o.type in {'LIGHT','CAMERA'} for o in bpy.context.scene.objects), 'studio exported'
    points=[o.matrix_world@Vector(v) for o in meshes for v in o.bound_box]
    dims=[max(p[i] for p in points)-min(p[i] for p in points) for i in range(3)]
    assert all(abs(a-b)<.001 for a,b in zip(dims,expected['dimensions_m'])), (ext,dims)
    triangles=0; volumes={}
    for ob in meshes:
        mesh=ob.data; mesh.calc_loop_triangles(); triangles+=len(mesh.loop_triangles)
        assert mesh.uv_layers.active, ob.name+' missing UV'
        assert all(p.area>1e-10 for p in mesh.polygons), ob.name+' degenerate face'
        volume=sum(mesh.vertices[t.vertices[0]].co.dot(mesh.vertices[t.vertices[1]].co.cross(mesh.vertices[t.vertices[2]].co))/6 for t in mesh.loop_triangles)
        assert volume>0, (ob.name,'inverted normals',volume)
        volumes[ob.name]=round(volume,6)
        assert all(math.isfinite(v) for pt in mesh.vertices for v in pt.co)
        for poly in mesh.polygons: assert mesh.materials[poly.material_index] is not None
    assert triangles==expected['total_triangles'], (ext,triangles)
    for label in ('FL','FR','RL','RR'):
        assert bpy.data.objects['11_Nozzle_'+label].parent.name=='10_Booster_'+label
        assert bpy.data.objects['12_Core_'+label].parent.name=='10_Booster_'+label
    results[ext]={'mesh_objects':len(meshes),'triangles':triangles,'dimensions_m':dims,'positive_signed_volumes':True,'UVs':True,'component_names_and_hierarchy':True,'no_studio_objects':True}
# Inspect GLB's actual sampler, embedded images and PBR definitions.
data=(ROOT/'CoheteVoxel.glb').read_bytes(); magic,version,length=struct.unpack_from('<4sII',data)
assert magic==b'glTF' and version==2 and length==len(data)
size,kind=struct.unpack_from('<I4s',data,12); gltf=json.loads(data[20:20+size])
assert all(s.get('magFilter')==9728 for s in gltf['samplers']), 'not nearest'
assert all('bufferView' in i for i in gltf['images']), 'texture not embedded'
results['glb']['nearest_sampler']=True; results['glb']['embedded_texture']=True
results['status']='PASS'
(ROOT/'validation_report.json').write_text(json.dumps(results,indent=2))
print('VX_VALIDATION_OK',json.dumps(results))

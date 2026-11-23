import bpy,json
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[1]
manifest=json.loads((ROOT/'variantes/manifest.json').read_text())
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'variantes/CoheteVoxel_Variantes.blend'))
roots=[o for o in bpy.context.scene.objects if o.type=='EMPTY' and o.parent is None]
assert len(roots)==4, [o.name for o in roots]
results=[]
for row in manifest:
    ob=bpy.data.objects[row['folder']]
    meshes=[o for o in ob.children_recursive if o.type=='MESH']
    assert len(meshes)==row['pieces'],(row['id'],len(meshes))
    points=[o.matrix_world@Vector(p) for o in meshes for p in o.bound_box]
    bounds=[[min(p[i] for p in points),max(p[i] for p in points)] for i in range(3)]
    dims=[hi-lo for lo,hi in bounds]
    assert all(abs(a-b)<.001 for a,b in zip(dims,row['dimensions_m'])),(row['id'],dims)
    assert abs(bounds[2][0])<.001, (row['id'],'not on common ground')
    assert all(p.use_smooth==False for o in meshes for p in o.data.polygons)
    results.append({'id':row['id'],'pieces':len(meshes),'dimensions_m':dims,'bounds_m':bounds})
for left,right in zip(results,results[1:]):assert left['bounds_m'][0][1]<right['bounds_m'][0][0], 'models overlap'
assert len([o for o in bpy.context.scene.objects if o.type=='LIGHT'])==3
assert len([o for o in bpy.context.scene.objects if o.type=='CAMERA'])==3
(ROOT/'variantes/comparison_validation.json').write_text(json.dumps({'status':'PASS','common_scale_and_floor':True,'no_overlap':True,'models':results},indent=2))
print('VX_COMPARISON_OK',json.dumps(results))

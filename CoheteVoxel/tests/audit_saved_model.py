import bpy,json
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'variantes/02_Actual/CoheteVoxel.blend'))
objects={o.name:o for o in bpy.context.scene.objects if o.type=='MESH' and o.parent is not None}
def bounds(ob):
 points=[ob.matrix_world@v.co for v in ob.data.vertices]
 lo=Vector([min(p[i] for p in points) for i in range(3)]);hi=Vector([max(p[i] for p in points) for i in range(3)])
 return (lo+hi)/2,hi-lo
allpoints=[o.matrix_world@v.co for o in objects.values() for v in o.data.vertices]
center=Vector([(min(p[i] for p in allpoints)+max(p[i] for p in allpoints))/2 for i in range(3)])
results=[]
def check(a,b,axis):
 ca,sa=bounds(objects[a]);cb,sb=bounds(objects[b]);ca[axis]=2*center[axis]-ca[axis]
 error=(ca-cb).length;size_error=(sa-sb).length
 assert error<.000002 and size_error<.000002,(a,b,error,size_error)
 results.append({'pair':a+' / '+b,'mirror_error_m':error,'size_error_m':size_error})
for p in ['10_Booster_','11_Nozzle_','12_Core_']:
 for a,b,axis in [('FL','FR',0),('RL','RR',0),('FL','RL',1),('FR','RR',1)]:check(p+a,p+b,axis)
for p in ['20_Fin_','21_Hinge_','03_Window_']:
 for a,b,axis in [('Left','Right',0),('Front','Rear',1)]:check(p+a,p+b,axis)
for name in ['02_Cabin','04_Nose','05_Antenna']:
 c,size=bounds(objects[name]);assert abs(c.x-center.x)<.000002 and abs(c.y-center.y)<.000002
report={'status':'PASS','file':'variantes/02_Actual/CoheteVoxel.blend','mesh_components':len(objects),'raw_horizontal_symmetry_axis_m':[center.x,center.y],'note':'The half-voxel origin is normalized to the Unity gameplay axis by CentrarModeloVisual at Awake and by the Editor balance tool.','pairs':results}
(ROOT/'FlightPreview/saved_mesh_balance_report.json').write_text(json.dumps(report,indent=2))
print('SAVED_MESH_BALANCE_PASS',len(results),'pairs',list(center))

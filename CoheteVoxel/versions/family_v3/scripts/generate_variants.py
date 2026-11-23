"""blender -b --factory-startup -t 8 --python scripts/generate_variants.py
Builds variants independently and adds all four rockets side by side in Blender.
"""
import bpy, json, sys, runpy, shutil, argparse
from pathlib import Path
from mathutils import Vector
parser=argparse.ArgumentParser();parser.add_argument('--skip-render',action='store_true')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'variantes'; OUT.mkdir(exist_ok=True)
BASELINE=OUT/'02_Actual'; BASELINE.mkdir(exist_ok=True)
if not (BASELINE/'CoheteVoxel.blend').exists():
    shutil.copy2(ROOT/'CoheteVoxel.blend',BASELINE/'CoheteVoxel.blend')
for name in ('CoheteVoxel.fbx','CoheteVoxel.glb','config.json','geometry_report.json','validation_report.json'):
    if not (BASELINE/name).exists():shutil.copy2(ROOT/name,BASELINE/name)
if not (BASELINE/'textures').exists():shutil.copytree(ROOT/'textures',BASELINE/'textures')
base=json.loads((BASELINE/'config.json').read_text())
profiles=[('ligera','01_Ligera',.065,-4.8,'01 / LIGERA'),('actual','02_Actual',.07,-1.6,'02 / ACTUAL'),('expedicion','03_Expedicion',.07,1.6,'03 / EXPEDICION'),('robusta','04_Robusta',.075,5.0,'04 / ROBUSTA')]
manifest=[]
for kind,folder,scale,x,label in profiles:
    if kind=='actual':
        report=json.loads((BASELINE/'geometry_report.json').read_text()); path=BASELINE/'CoheteVoxel.blend'
    else:
        dst=OUT/folder;dst.mkdir(exist_ok=True)
        cfg={**base,'voxel_size':scale,'variant':kind}; config=dst/'config.json';config.write_text(json.dumps(cfg,indent=2)+'\n')
        bpy.ops.wm.read_factory_settings(use_empty=False)
        sys.argv=['blender','--','--config',str(config),'--output',str(dst),'--skip-render']
        runpy.run_path(str(ROOT/'scripts/generate.py'),run_name='__main__')
        report=json.loads((dst/'geometry_report.json').read_text());path=dst/'CoheteVoxel.blend'
        # Round-trip both formats before assembling the presentation.
        sys.argv=['blender','--','--root',str(dst)]
        runpy.run_path(str(ROOT/'scripts/validate.py'),run_name='__main__')
    manifest.append({'id':kind,'folder':folder,'label':label,'blender':str(path.relative_to(ROOT)),'x_m':x,'voxel_size_m':scale,'dimensions_m':report['dimensions_m'],'triangles':report['total_triangles'],'pieces':len(report['components'])})

# Start from the saved current rocket, then append real editable meshes, not proxies.
bpy.ops.wm.open_mainfile(filepath=str(BASELINE/'CoheteVoxel.blend'))
scene=bpy.context.scene
# Replace the single-object studio with a gallery studio.
for ob in list(scene.objects):
    if ob.name.startswith(('Camera_','StudioFloor','DisplayPlinth')) or ob.type=='LIGHT': bpy.data.objects.remove(ob,do_unlink=True)
existing=[ob for ob in scene.objects if ob.type in {'MESH','EMPTY'}]
currentroot=next(o for o in existing if o.type=='EMPTY' and o.parent is None)
currentroot.name='02_Actual'; currentroot.location=(-1.6-.035,-.035,0)
shared={m.name:m for m in bpy.data.materials if m.name.startswith('VX_')}
rootmap={'actual':currentroot}
for row in manifest:
    if row['id']=='actual':continue
    with bpy.data.libraries.load(str(ROOT/row['blender']),link=False) as (src,dst):
        dst.collections=[n for n in src.collections if n.startswith('ROCKET | export')]
    collection=dst.collections[0];scene.collection.children.link(collection);collection.name=row['folder']
    objects=list(collection.all_objects);root=next(o for o in objects if o.type=='EMPTY' and o.parent is None)
    root.name=row['folder'];root.location=(row['x_m']-row['voxel_size_m']/2,-row['voxel_size_m']/2,0)
    rootmap[row['id']]=root
    for ob in objects:
        if ob.type=='MESH':
            for i,m in enumerate(ob.data.materials):
                key=m.name.split('.')[0]
                if key in shared:ob.data.materials[i]=shared[key]
            ob.name=row['folder']+'__'+ob.name.split('.')[0]
# Original collection includes only current model; keep a clear Outliner.
for collection in currentroot.users_collection: collection.name='02_Actual'
studio=bpy.data.collections.new('GALLERY | lights labels cameras');scene.collection.children.link(studio)
def linkstudio(ob):
    for c in list(ob.users_collection):c.objects.unlink(ob)
    studio.objects.link(ob)
def mat(name,color,metal=0):
    m=bpy.data.materials.new(name);m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=.65
    return m
floor_mat=mat('Gallery_Floor',(.085,.105,.13));pad_mat=mat('Gallery_Pads',(.13,.16,.19),.25);text_mat=mat('Gallery_Lettering',(.53,.66,.7))
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.11));o=bpy.context.object;linkstudio(o);o.data.materials.append(floor_mat)
for row in manifest:
    bpy.ops.mesh.primitive_cube_add(size=1,location=(row['x_m'],0,-.055));o=bpy.context.object;o.name='Pad_'+row['folder'];o.dimensions=(2.95,3.8,.10);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);linkstudio(o);o.data.materials.append(pad_mat)
    curve=bpy.data.curves.new('Label_'+row['folder'],'FONT');curve.body=row['label'];curve.align_x='CENTER';curve.size=.19;curve.extrude=0
    o=bpy.data.objects.new('Label_'+row['folder'],curve);studio.objects.link(o);o.location=(row['x_m'],-1.65,.002);o.data.materials.append(text_mat)
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
for name,pos,power,size,color in [('Key',(-5,-8,12),4200,9,(.88,.95,1)),('Fill',(8,-4,8),2600,8,(.8,.9,1)),('Rim',(1,7,11),4200,7,(1,.86,.72))]:
    d=bpy.data.lights.new('Gallery_'+name,'AREA');d.energy=power;d.size=size;d.color=color
    o=bpy.data.objects.new('Gallery_'+name,d);studio.objects.link(o);o.location=pos;aim(o,(0,0,2.6))
scene.world.use_nodes=True;bg=scene.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.18,.23,.3,1);bg.inputs[1].default_value=.5
cameras={}
for name,pos,scale,target in [('isometrica',(7,-30,14),14.9,(.1,0,2.65)),('frontal',(.1,-30,2.7),14.0,(.1,0,2.7)),('superior',(.1,0,30),14.0,(.1,0,0))]:
    d=bpy.data.cameras.new('Gallery_'+name);d.type='ORTHO';d.ortho_scale=scale
    o=bpy.data.objects.new('Gallery_'+name,d);studio.objects.link(o);o.location=pos;aim(o,target);cameras[name]=o
scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=48;scene.cycles.use_denoising=True
scene.render.resolution_x=1800;scene.render.resolution_y=1100;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX'
scene.camera=cameras['isometrica']
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D': area.spaces.active.region_3d.view_perspective='CAMERA'
# Save a separate comparison and also show the variants beside the current rocket
# in the primary project requested by the user. Original independent exports remain.
for im in bpy.data.images:
    if im.source=='FILE' and not im.packed_file:
        try: im.pack()
        except RuntimeError: pass
(OUT/'manifest.json').write_text(json.dumps(manifest,indent=2))
scene['variant_order']='Light / current / expedition / heavy; common meter scale'
scene.camera=cameras['isometrica']
bpy.ops.object.select_all(action='DESELECT');rootmap['actual'].select_set(True);bpy.context.view_layer.objects.active=rootmap['actual']
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'CoheteVoxel_Variantes.blend'))
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'CoheteVoxel.blend'))
renders=OUT/'renders';renders.mkdir(exist_ok=True)
if not args.skip_render:
    for name,cam in cameras.items():
        scene.camera=cam;scene.render.filepath=str(renders/(name+'.png'));bpy.ops.render.render(write_still=True)
scene.camera=cameras['isometrica'];scene.render.filepath=str(renders/'isometrica.png')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'CoheteVoxel_Variantes.blend'))
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'CoheteVoxel.blend'))
print('VX_VARIANTS_OK',json.dumps(manifest))
# Blender may stall in the local audio driver's shutdown; flush after saved outputs.
sys.stdout.flush()

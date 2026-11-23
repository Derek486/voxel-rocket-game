"""Blender 4+/5+, stdlib only. Geometry axes: +Z up, -Y front. Units: meters."""
import bpy, math, json, random, argparse, sys
from pathlib import Path
from collections import defaultdict
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
p = argparse.ArgumentParser()
p.add_argument('--config', default=str(ROOT / 'config.json'))
p.add_argument('--output', default=str(ROOT))
p.add_argument('--skip-render', action='store_true')
a = p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
OUT = Path(a.output).resolve(); OUT.mkdir(parents=True, exist_ok=True)
for d in ('textures', 'renders'): (OUT/d).mkdir(exist_ok=True)
cfg = json.loads(Path(a.config).read_text()); S = cfg['voxel_size']
assert S > 0
rng = random.Random(cfg['seed'])
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
for data in list(bpy.data.materials): bpy.data.materials.remove(data)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'; scene.unit_settings.scale_length = 1
model = bpy.data.collections.new('ROCKET | export'); scene.collection.children.link(model)
studio = bpy.data.collections.new('STUDIO | presentation only'); scene.collection.children.link(studio)
root = bpy.data.objects.new('VX_01_Rocket', None); model.objects.link(root)
root['front'] = '-Y in Blender; +Z in Unity'; root['units'] = 'meters'
root['design_version']='V2 slim / Cohete.blend1 proportions'

# A padded 4x2 atlas: nearest sampling, no image processing dependencies.
names = list(cfg['palette']); W,H,T = 128,64,32
atlas = bpy.data.images.new('VX_PixelAtlas', width=W, height=H, alpha=True)
def srgb_to_linear(c):
    v=max(0,min(255,c))/255
    return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
pixels=[]
for y in range(H):
    for x in range(W):
        idx = (y//T)*4+x//T; color=cfg['palette'][names[idx]]
        # Restrained, large enough pixels: avoid noisy white speckling.
        delta = rng.choice([-2,-1,0,0,0,0,1,2])
        if (x%T)//4 == 2 and (y%T)//4 == 5: delta -= 2
        pixels.extend([srgb_to_linear(c+delta) for c in color]+[1])
atlas.pixels.foreach_set(pixels); atlas.filepath_raw=str(OUT/'textures/VX_PixelAtlas.png'); atlas.file_format='PNG'; atlas.save()
materials=[]
for name, metal, rough, emission in [('VX_Hull',.15,.7,0),('VX_Metal',.65,.48,0),('VX_Glass',.45,.22,0),('VX_Light',.15,.35,.65)]:
    mat=bpy.data.materials.new(name); mat.use_nodes=True
    bs=mat.node_tree.nodes.get('Principled BSDF'); bs.inputs['Metallic'].default_value=metal; bs.inputs['Roughness'].default_value=rough
    tex=mat.node_tree.nodes.new('ShaderNodeTexImage'); tex.image=atlas; tex.interpolation='Closest'; tex.extension='EXTEND'
    mat.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    if emission:
        mat.node_tree.links.new(tex.outputs['Color'],bs.inputs['Emission Color']); bs.inputs['Emission Strength'].default_value=emission
    materials.append(mat)

# One occupied cell has exactly one owner. No overlapping solids.
cells={}; pivots={}
def put(x,y,z,owner,color,material=0): cells[(x,y,z)] = (owner,names.index(color),material)
def box(x0,x1,y0,y1,z0,z1,owner,color,material=0):
    for x in range(x0,x1):
        for y in range(y0,y1):
            for z in range(z0,z1): put(x,y,z,owner,color,material)
def section(x,y,r): return x*x+y*y <= (r+.5)**2
def column(cx,cy,z0,z1,r,owner,color,material=0):
    for z in range(z0,z1):
        for x in range(-math.ceil(r),math.ceil(r)+1):
            for y in range(-math.ceil(r),math.ceil(r)+1):
                if section(x,y,r): put(cx+x,cy+y,z,owner,color,material)

# V2 proportions reference: ../Cohete.blend1, tall narrow hull and small fins.
# Digital circular sections give curved silhouettes without non-voxel surfaces.
# Grid dimensions are intentionally here, while physical scale/palette live in config.
for z in range(6,38):
    radius=5.5 if z<8 else 6.3 if z<11 else 7
    color='graphite' if z<9 else 'shadow' if z in (11,35) else 'hull'
    column(0,0,z,z+1,radius,'01_Fuselage',color)
pivots['01_Fuselage']=(.5,.5,6)
# A continuous cabin profile, no oversized collar. Small flush windows.
for z in range(38,44):
    radius=7 if z<42 else 6.7
    column(0,0,z,z+1,radius,'02_Cabin','hull')
    if 39<=z<=41:
        for q in range(-2,3):
            for x,y,label in [(q,-7,'Front'),(q,7,'Rear'),(-7,q,'Left'),(7,q,'Right')]:
                put(x,y,z,'03_Window_'+label,'cyan' if z==41 and q==-1 else 'glass',2)
# Ogive-like curved nose sampled on a cube grid: finer steps than V1 pyramid.
for z in range(44,56):
    radius=max(0,6.7*math.cos((z-43)/13*math.pi/2))
    column(0,0,z,z+1,radius,'04_Nose','hull' if z<53 else 'steel')
pivots['04_Nose']=(.5,.5,44)
box(0,1,0,1,56,62,'05_Antenna','graphite',1)
box(0,1,0,1,62,63,'05_Antenna','copper',0)

# Four compact thrusters clustered UNDER the body, rather than side tanks.
for cx,cy,label in [(-3,-3,'FL'),(3,-3,'FR'),(-3,3,'RL'),(3,3,'RR')]:
    owner='10_Booster_'+label; pivots[owner]=(cx+.5,cy+.5,6)
    column(cx,cy,4,6,2,owner,'graphite',1)
    for z in range(0,4):
        radius=2 if z<2 else 1
        for x in range(-radius,radius+1):
            for y in range(-radius,radius+1):
                if section(x,y,radius) and not section(x,y,0):
                    put(cx+x,cy+y,z,'11_Nozzle_'+label,'steel' if z==0 else 'graphite',1)
    column(cx,cy,3,4,0,'12_Core_'+label,'cyan',3)

# Thin swept fins, only one cell thick, with a very small copper tip marking.
for dx,dy,label in [(1,0,'Right'),(-1,0,'Left'),(0,-1,'Front'),(0,1,'Rear')]:
    owner='20_Fin_'+label; pivots[owner]=(dx*6+.5,dy*6+.5,11)
    for z in range(3,19):
        reach=13 if z<8 else max(7,13-(z-7)//2)
        inner=10 if z<6 else 6
        for r in range(inner,reach+1):
            color='copper' if r==reach and z in (5,6,7) else 'shadow'
            put(dx*r,dy*r,z,owner,color)
    for z in range(10,13):
        for t in (-1,1): put(dx*7+(t if dy else 0),dy*7+(t if dx else 0),z,'21_Hinge_'+label,'graphite',1)

# Quiet flush details replace the protruding service box and broad bands.
# Vertical seams and a small mission stripe on the front.
for z in range(15,32):
    put(-3,-6,z,'01_Fuselage','shadow')
    put(3,-6,z,'01_Fuselage','shadow')
for z in range(29,33): put(0,-7,z,'01_Fuselage','marking')
for x in (-1,0,1): put(x,-7,28,'01_Fuselage','copper')
# Compact maintenance hatch and recessed pixel vents, all within hull silhouette.
for x in range(-2,3):
    for z in range(18,24): put(x,-7,z,'30_ServicePanel','shadow')
for z in (19,21):
    for x in range(-1,2): put(x,-7,z,'31_Vents','graphite',1)
put(2,-7,22,'32_Latch','copper')
# Rear vertical conduit stays flush with the shell.
for z in range(15,31): put(0,7,z,'33_RearSpine','graphite',1)
for z in (16,24,29): put(0,7,z,'34_RearClips','steel',1)

# Optional sibling designs share the atlas, mesher, pivots and export pipeline.
if cfg.get('variant') in ('ligera','actual','expedicion','robusta'):
    import importlib.util
    spec=importlib.util.spec_from_file_location('variant_shapes',Path(__file__).with_name('variant_shapes.py'))
    shapes=importlib.util.module_from_spec(spec); spec.loader.exec_module(shapes)
    cells,pivots=shapes.build(cfg)
    root['design_version']='V3 family / '+cfg['variant']

# Greedy surface meshing per component, material, direction and plane.
# Preserve only seam caps between independently animated objects. Within an
# object all hidden voxel faces disappear; coplanar equal-color faces merge.
groups=defaultdict(dict); hidden=0; seams=0
for pos,(owner,col,mat) in cells.items():
    for axis in range(3):
        uv=[j for j in range(3) if j!=axis]
        for sign in (-1,1):
            nb=list(pos); nb[axis]+=sign; other=cells.get(tuple(nb))
            if other and other[0]==owner: hidden+=1; continue
            if other: seams+=1
            plane=pos[axis]+(1 if sign>0 else 0)
            groups[(owner,axis,sign,plane,col,mat)][(pos[uv[0]],pos[uv[1]])]=True
geo=defaultdict(lambda: [[],[],[],[]])
for (owner,axis,sign,plane,col,mat),mask in sorted(groups.items()):
    uv=[j for j in range(3) if j!=axis]
    while mask:
        u,v=min(mask); w=1
        while (u+w,v) in mask: w+=1
        h=1
        while all((u+i,v+h) in mask for i in range(w)): h+=1
        for i in range(w):
            for j in range(h): del mask[(u+i,v+j)]
        verts,faces,cols,mats=geo[owner]; offset=len(verts)
        corners=[(u,v),(u+w,v),(u+w,v+h),(u,v+h)]
        # For sorted in-plane axes, cross product is -Y only for axis=1.
        if sign != (-1 if axis==1 else 1): corners.reverse()
        for aa,bb in corners:
            xyz=[0,0,0]; xyz[axis]=plane; xyz[uv[0]]=aa; xyz[uv[1]]=bb; verts.append(tuple(xyz))
        faces.append(tuple(range(offset,offset+4))); cols.append(col); mats.append(mat)
objects=[]; totals={}
for owner,(verts,faces,cols,mats) in sorted(geo.items()):
    pivot=pivots.get(owner,tuple((min(v[i] for v in verts)+max(v[i] for v in verts))/2 for i in range(3)))
    # Weld vertices without modifying normals or hard edges.
    unique={}; remap=[]; coordinates=[]
    for v in verts:
        if v not in unique:
            unique[v]=len(coordinates); coordinates.append(tuple((v[i]-pivot[i])*S for i in range(3)))
        remap.append(unique[v])
    mesh=bpy.data.meshes.new(owner+'_Mesh'); mesh.from_pydata(coordinates,[],[tuple(remap[i] for i in f) for f in faces]); mesh.update()
    ob=bpy.data.objects.new(owner,mesh); model.objects.link(ob); ob.parent=root; ob.location=Vector(pivot)*S
    for mat in materials: mesh.materials.append(mat)
    layer=mesh.uv_layers.new(name='UVMap')
    for poly,col,mi in zip(mesh.polygons,cols,mats):
        poly.material_index=mi; poly.use_smooth=False
        tx,ty=col%4,col//4
        # Half-pixel + one-pixel guard to prevent tile bleeding on export.
        us=[((tx*T+1.5)/W,(ty*T+1.5)/H),((tx*T+T-1.5)/W,(ty*T+1.5)/H),((tx*T+T-1.5)/W,(ty*T+T-1.5)/H),((tx*T+1.5)/W,(ty*T+T-1.5)/H)]
        for li,co in zip(poly.loop_indices,us): layer.data[li].uv=co
    ob['component']=owner; ob['animation_ready']=True
    assert not mesh.validate(verbose=True), owner+' invalid mesh'
    totals[owner]={'vertices':len(mesh.vertices),'quads':len(mesh.polygons),'triangles':len(mesh.polygons)*2}
    objects.append(ob)

# Related parts follow their animation assembly while retaining world transforms.
by_name={ob.name:ob for ob in objects}
def reparent(ob,parent):
    bpy.context.view_layer.update()
    matrix=ob.matrix_world.copy(); ob.parent=parent; ob.matrix_world=matrix
for label in ('FL','FR','RL','RR'):
    shell=by_name['10_Booster_'+label]
    for prefix in ('11_Nozzle_','12_Core_'): reparent(by_name[prefix+label],shell)
for label in ('Front','Rear','Left','Right'):
    reparent(by_name['03_Window_'+label],by_name['02_Cabin'])
reparent(by_name['05_Antenna'],by_name['04_Nose'])

# Studio deliberately outside the export collection.
def relocate(ob,collection):
    for c in list(ob.users_collection): c.objects.unlink(ob)
    collection.objects.link(ob)
def plain_material(name,color,metal=0,rough=.7):
    m=bpy.data.materials.new(name); m.diffuse_color=(*color,1); m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF'); bs.inputs['Base Color'].default_value=(*color,1); bs.inputs['Metallic'].default_value=metal; bs.inputs['Roughness'].default_value=rough
    return m
U=S/.07
bpy.ops.mesh.primitive_plane_add(size=100*U, location=(0,0,-.10*U)); floor=bpy.context.object; floor.name='StudioFloor'; relocate(floor,studio)
floor.data.materials.append(plain_material('StudioSlate',(.10,.125,.15)))
# Squared plinth supports voxel aesthetic.
bpy.ops.mesh.primitive_cube_add(size=1,location=(S/2,S/2,-.06*U)); platform=bpy.context.object; platform.name='DisplayPlinth'; platform.dimensions=(2.6*U,2.6*U,.08*U); bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); relocate(platform,studio)
platform.data.materials.append(plain_material('Plinth',(.13,.16,.19),.4))
def aim(ob,target): ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
for name,loc,power,size,color in [('Key',(-3,-4,7),850,4,(.88,.94,1)),('Fill',(4,-2,4),550,3,(.75,.87,1)),('Rim',(1,3,6),1150,3,(1,.84,.67))]:
    data=bpy.data.lights.new(name,'AREA'); data.energy=power*U*U; data.shape='DISK'; data.size=size*U; data.color=color
    ob=bpy.data.objects.new(name,data); studio.objects.link(ob); ob.location=Vector(loc)*U; aim(ob,(S/2,S/2,2.2*U))
scene.world.color=(.25,.25,.25)
scene.world.use_nodes=True; scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.18,.23,.32,1); scene.world.node_tree.nodes['Background'].inputs[1].default_value=.45
scene.render.engine='CYCLES'; scene.cycles.device='CPU'; scene.cycles.samples=cfg['samples']; scene.cycles.use_denoising=True
scene.render.resolution_x=cfg['render_resolution']; scene.render.resolution_y=cfg['render_resolution']; scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'; scene.view_settings.view_transform='AgX'
cameras={}
HEIGHT=(max(p[2] for p in cells)+1)*S
WIDTH=(max(p[0] for p in cells)+1-min(p[0] for p in cells))*S
center=(S/2,S/2,HEIGHT/2)
for name,loc,scale,target in [('isometrica',(7,-11,6.5),5.1,center),('frontal',(.035,-12,2.2),5.1,center),('lateral',(12,.035,2.2),5.1,center),('superior',(.035,.035,14),2.9,(S/2,S/2,0))]:
    data=bpy.data.cameras.new(name); data.type='ORTHO'; data.ortho_scale=max(scale*U,HEIGHT*1.18) if name!='superior' else max(scale*U,WIDTH*1.4)
    cam=bpy.data.objects.new('Camera_'+name,data); studio.objects.link(cam); cam.location=Vector(loc)*U; aim(cam,target); cameras[name]=cam
scene.camera=cameras['isometrica']
# Only model objects are exported: no studio/cameras, applied units, named pivots.
bpy.ops.object.select_all(action='DESELECT'); root.select_set(True)
for ob in objects: ob.select_set(True)
bpy.context.view_layer.objects.active=root
bpy.ops.export_scene.fbx(filepath=str(OUT/'CoheteVoxel.fbx'),use_selection=True,object_types={'EMPTY','MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=False,path_mode='COPY',embed_textures=True,mesh_smooth_type='FACE',use_mesh_modifiers=True)
bpy.ops.export_scene.gltf(filepath=str(OUT/'CoheteVoxel.glb'),export_format='GLB',use_selection=True,export_yup=True,export_texcoords=True,export_normals=True,export_materials='EXPORT')
atlas.pack(); atlas.filepath='//textures/VX_PixelAtlas.png'
scene.camera=cameras['isometrica']
# Nice initial viewport framing in saved project.
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_perspective='CAMERA'
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'CoheteVoxel.blend'))
report={'seed':cfg['seed'],'voxel_size_m':S,'occupied_voxels':len(cells),'removed_internal_faces':hidden,'retained_animation_seam_faces_before_merging':seams,'components':totals,'total_vertices':sum(t['vertices'] for t in totals.values()),'total_triangles':sum(t['triangles'] for t in totals.values()),'dimensions_m':[round((max(p[i] for p in cells)+1-min(p[i] for p in cells))*S,4) for i in range(3)],'texture':'128x64 RGBA, nearest','note':'Closed seam caps intentionally preserved for independent animation. Greedy meshing may create coplanar T junctions; designed for rigid game props, not subdivision.'}
(OUT/'geometry_report.json').write_text(json.dumps(report,indent=2))
if not a.skip_render:
    for name,cam in cameras.items():
        scene.camera=cam; scene.render.filepath=str(OUT/'renders'/f'{name}.png'); bpy.ops.render.render(write_still=True)
scene.camera=cameras['isometrica']; scene.render.filepath='//renders/isometrica.png'
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'CoheteVoxel.blend'))
print('VX_BUILD_OK',json.dumps({k:report[k] for k in ['total_vertices','total_triangles','dimensions_m']}))

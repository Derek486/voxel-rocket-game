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

# A padded 4x2 atlas: nearest sampling, no image processing dependencies.
names = list(cfg['palette']); W,H,T = 128,64,32
atlas = bpy.data.images.new('VX_PixelAtlas', width=W, height=H, alpha=True)
pixels=[]
for y in range(H):
    for x in range(W):
        idx = (y//T)*4+x//T; color=cfg['palette'][names[idx]]
        # Restrained, large enough pixels: avoid noisy white speckling.
        delta = rng.choice([-5,-3,0,0,0,0,2,4])
        if (x%T)//4 == 2 and (y%T)//4 == 5: delta -= 5
        pixels.extend([max(0,min(255,c+delta))/255 for c in color]+[1])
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
def section(x,y,r): return max(abs(x),abs(y))<=r and abs(x)+abs(y)<=int(r*1.65)
def column(cx,cy,z0,z1,r,owner,color,material=0):
    for z in range(z0,z1):
        for x in range(-r,r+1):
            for y in range(-r,r+1):
                if section(x,y,r): put(cx+x,cy+y,z,owner,color,material)

# Pressure hull, restrained banding and stepped underside.
for z in range(5,29):
    r=5 if z<7 else 6 if z<9 else 7
    col='graphite' if z<9 or z in (10,24) else 'orange' if z in (11,12,23) else 'ivory'
    column(0,0,z,z+1,r,'01_Fuselage',col,1 if z<9 else 0)
pivots['01_Fuselage']=(.5,.5,5)
for z in range(29,36):
    r=6 if z<33 else 5
    column(0,0,z,z+1,r,'02_Cabin','graphite' if z in (29,34) else 'ivory')
    if 30<=z<=32:
        # Four inset windows, each independently addressable; solid opaque glazing.
        for q in range(-3,4):
            for x,y,label in [(q,-r,'Front'),(q,r,'Rear'),(-r,q,'Left'),(r,q,'Right')]:
                color='cyan' if z==32 and q in (-2,-1) else 'glass'
                put(x,y,z,'03_Window_'+label,color,2)
for z,r in [(36,5),(37,4),(38,4),(39,3),(40,3),(41,2),(42,2),(43,1),(44,1)]:
    column(0,0,z,z+1,r,'04_Nose','orange' if z>=41 else 'ivory')
pivots['04_Nose']=(.5,.5,36)
box(0,1,0,1,45,47,'05_Antenna','steel',1)

# Four diagonal boosters, independent shells/nozzles/engine cores.
for cx,cy,label in [(-9,-9,'FL'),(9,-9,'FR'),(-9,9,'RL'),(9,9,'RR')]:
    owner='10_Booster_'+label
    pivots[owner]=(cx+.5,cy+.5,14)
    for z in range(4,24):
        r=3 if z<20 else 2 if z<23 else 1
        col='graphite' if z in (4,5,17) else 'orange' if z in (6,7,18,19) else 'ivory'
        column(cx,cy,z,z+1,r,owner,col)
    # Side brace bridges to the pressure hull. It belongs to the hull assembly.
    sx=1 if cx>0 else -1; sy=1 if cy>0 else -1
    for z in (9,16):
        box(min(sx*4,cx)+0,max(sx*4,cx)+1,min(sy*4,cy),max(sy*4,cy)+1,z,z+2,'06_Braces','graphite',1)
    for z in range(0,4):
        r=3 if z<2 else 2
        for x in range(-r,r+1):
            for y in range(-r,r+1):
                if section(x,y,r) and not section(x,y,r-1):
                    put(cx+x,cy+y,z,'11_Nozzle_'+label,'steel' if z==0 else 'graphite',1)
    box(cx-1,cx+2,cy-1,cy+2,3,4,'12_Core_'+label,'cyan',3)
    # Vertical dark inset service panel and light on each outer face.
    for z in range(10,16):
        put(cx,cy+sy*3,z,owner,'graphite',1)
    put(cx,cy+sy*3,15,owner,'cyan',3)

# Four stair-profile fins; hinge origin at root for animation.
for dx,dy,label in [(1,0,'Right'),(-1,0,'Left'),(0,-1,'Front'),(0,1,'Rear')]:
    owner='20_Fin_'+label; pivots[owner]=(dx*7+.5,dy*7+.5,10)
    for z in range(2,18):
        reach=16 if z<6 else 16-(z-5)//2
        for r in range(7,reach):
            for t in range(-1,2):
                x=dx*r+(t if dy else 0); y=dy*r+(t if dx else 0)
                col='graphite' if z<4 else 'orange' if r>=reach-2 else 'ivory'
                put(x,y,z,owner,col)
    # Central mechanical hinge block.
    for r in range(7,9):
        for t in range(-2,3):
            for z in range(9,12): put(dx*r+(t if dy else 0),dy*r+(t if dx else 0),z,'21_Hinge_'+label,'steel',1)

# Front equipment plate: vents, latch, small checkered mission identifier.
box(-3,4,-9,-7,17,22,'30_ServicePanel','graphite',1)
for z in (18,20): box(-2,3,-10,-9,z,z+1,'31_Vents','steel',1)
box(4,6,-8,-7,18,21,'32_Latch','orange')
for x in range(-2,3):
    for z in range(25,28):
        if (x+z)%2==0: put(x,-7,z,'01_Fuselage','white')
# Rear service spine.
box(-1,2,8,9,14,23,'33_RearSpine','graphite',1)
for z in (15,18,21): box(-1,2,9,10,z,z+1,'34_RearClips','orange')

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
bpy.ops.mesh.primitive_plane_add(size=200, location=(0,0,-.16)); floor=bpy.context.object; floor.name='StudioFloor'; relocate(floor,studio)
floor.data.materials.append(plain_material('StudioSlate',(.045,.065,.09)))
# Squared plinth supports voxel aesthetic.
bpy.ops.mesh.primitive_cube_add(size=1,location=(.1,.1,-.10)); platform=bpy.context.object; platform.name='DisplayPlinth'; platform.dimensions=(7.4,7.4,.12); bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); relocate(platform,studio)
platform.data.materials.append(plain_material('Plinth',(.09,.13,.18),.4))
def aim(ob,target): ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
for name,loc,power,size,color in [('Key',(-6,-10,16),2300,9,(.85,.93,1)),('Fill',(9,-4,8),1500,7,(.72,.87,1)),('Rim',(2,8,13),2700,6,(1,.65,.36))]:
    data=bpy.data.lights.new(name,'AREA'); data.energy=power; data.shape='DISK'; data.size=size; data.color=color
    ob=bpy.data.objects.new(name,data); studio.objects.link(ob); ob.location=loc; aim(ob,(0,0,4))
scene.world.color=(.25,.25,.25)
scene.world.use_nodes=True; scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.18,.23,.32,1); scene.world.node_tree.nodes['Background'].inputs[1].default_value=.45
scene.render.engine='CYCLES'; scene.cycles.device='CPU'; scene.cycles.samples=cfg['samples']; scene.cycles.use_denoising=True
scene.render.resolution_x=cfg['render_resolution']; scene.render.resolution_y=cfg['render_resolution']; scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'; scene.view_settings.view_transform='AgX'
cameras={}
center=(.1,.1,4.5)
for name,loc,scale,target in [('frontal',(.1,-24,4.5),11,center),('lateral',(24,.1,4.5),11,center),('superior',(.1,.1,27),8,(.1,.1,0)),('isometrica',(15,-22,15),12,center)]:
    data=bpy.data.cameras.new(name); data.type='ORTHO'; data.ortho_scale=scale
    cam=bpy.data.objects.new('Camera_'+name,data); studio.objects.link(cam); cam.location=loc; aim(cam,target); cameras[name]=cam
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

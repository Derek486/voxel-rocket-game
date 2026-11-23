"""Install additive variants, preserving the current model and all Unity GUIDs."""
from pathlib import Path
import json,shutil,hashlib,argparse
ROOT=Path(__file__).resolve().parents[1]
p=argparse.ArgumentParser();p.add_argument('project',nargs='?',default=str(ROOT.parent/'my-project'));a=p.parse_args()
project=Path(a.project).resolve()
assert (project/'ProjectSettings/ProjectVersion.txt').exists(), 'Not a Unity project'
dst=project/'Assets/CoheteVoxel';(dst/'Variants').mkdir(parents=True,exist_ok=True);(dst/'Editor').mkdir(exist_ok=True);(dst/'Variants/Textures').mkdir(exist_ok=True)
manifest=json.loads((ROOT/'variantes/manifest.json').read_text());layout=[]
for row in manifest:
    kind=row['id'];name={'actual':'Actual','ligera':'Ligera','expedicion':'Expedicion','robusta':'Robusta'}[kind]
    source=ROOT/Path(row['blender']).parent
    if kind=='actual':
        path='Assets/CoheteVoxel/CoheteVoxel.fbx'
        texture='Assets/CoheteVoxel/Textures/VX_PixelAtlas.png'
    else:
        shutil.copy2(source/'CoheteVoxel.fbx',dst/'Variants'/(name+'.fbx'))
        path='Assets/CoheteVoxel/Variants/'+name+'.fbx'
        shutil.copy2(source/'textures/VX_PixelAtlas.png',dst/'Variants/Textures'/(name+'_Atlas.png'))
        texture='Assets/CoheteVoxel/Variants/Textures/'+name+'_Atlas.png'
    layout.append({'id':name,'assetPath':path,'texturePath':texture,'x':row['x_m'],'pieces':row['pieces']})
(dst/'Variants/layout.json').write_text(json.dumps({'models':layout},indent=2))
shutil.copy2(ROOT/'unity/CoheteVoxelVariantsSetup.cs',dst/'Editor/CoheteVoxelVariantsSetup.cs')
revision=hashlib.sha256((ROOT/'family_styles.json').read_bytes()+json.dumps(layout,sort_keys=True).encode()).hexdigest()
(dst/'Variants/style_revision.txt').write_text(revision)
print('VX_VARIANTS_INSTALLED',dst/'Variants')

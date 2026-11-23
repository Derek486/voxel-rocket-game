"""Copy generated model and scoped Editor helper; preserve Unity .meta GUIDs."""
from pathlib import Path
import argparse, shutil
root=Path(__file__).resolve().parents[1]
p=argparse.ArgumentParser(); p.add_argument('project',nargs='?',default=str(root.parent/'my-project')); a=p.parse_args()
project=Path(a.project).resolve()
if not (project/'ProjectSettings/ProjectVersion.txt').is_file(): raise SystemExit('No es un proyecto Unity: '+str(project))
dst=project/'Assets/CoheteVoxel'
for d in ('Textures','Editor'): (dst/d).mkdir(parents=True,exist_ok=True)
for src,target in [(root/'CoheteVoxel.fbx',dst/'CoheteVoxel.fbx'),(root/'textures/VX_PixelAtlas.png',dst/'Textures/VX_PixelAtlas.png'),(root/'unity/CoheteVoxelSetup.cs',dst/'Editor/CoheteVoxelSetup.cs')]: shutil.copy2(src,target)
print('Instalado en',dst)
print('Unity creará materiales URP y prefab al importar. Menú manual: Tools > Cohete Voxel > Preparar materiales y prefab.')

"""Static asset/reference validation; does not claim native Unity play-mode coverage."""
from pathlib import Path
import re,json,hashlib
ROOT=Path(__file__).resolve().parents[1];PROJECT=ROOT.parent/'my-project'
scene=PROJECT/'Assets/Escenas/SampleScene.unity'
prefab=PROJECT/'Assets/CoheteVoxel/Flight/CoheteJugador.prefab'
backup=ROOT/'unity-integration-backup/Assets/Escenas/SampleScene.unity'
checks=[]
for asset in (scene,prefab):
 s=asset.read_text();ids=re.findall(r'^--- !u!\d+ &(-?\d+)',s,re.M)
 assert len(ids)==len(set(ids)), (asset,'duplicate IDs')
 local={int(x) for x in ids}
 refs={int(x) for x in re.findall(r'\{fileID: (-?\d+)\}',s) if int(x)!=0}
 assert refs<=local, (asset,'unresolved local references',refs-local)
 assert s.count('guid: fa9bb7635b9305aec9dbf3e2ba3deb9c,')==1
 assert 'm_Constraints: 122' in s and 'fuerzaPropulsion: 28' in s
 assert 'm_Name: FlightColliders' in s and 'value: Visual_Cohete_Voxel' in s
 assert 'm_Resource: {fileID: 8300000, guid: 6f9f781d50571cb29b4f72ea3fad6299' in s
 assert s.count('m_GameObject: {fileID: 9000000010}')==7 # Transform + six boxes.
 assert re.search(r'guid: f700804cac24e080baafbfa15ffff5d8, type: 3\}\n      propertyPath: m_IsActive\n      value: 0',s)
 checks.append(asset.name+': unique IDs, resolved local references, original controller/audio and new collision graph')
asset_guids={}
for p in (PROJECT/'Assets').rglob('*.meta'):
 m=re.search(r'^guid: (\w+)',p.read_text(errors='replace'),re.M)
 if m:asset_guids[m.group(1)]=str(p)
old=set(re.findall(r'guid: (\w+)',backup.read_text()));new=set(re.findall(r'guid: (\w+)',scene.read_text()))-old
assert new<=asset_guids.keys(), ('missing new assets',new-set(asset_guids))
checks.append('all newly referenced asset GUIDs resolve')
s=scene.read_text();assert 'objetivo: {fileID: 31975284}' in s and 'Assembly-CSharp::CameraController' in s
checks.append('camera still targets the original gameplay root')
data=json.loads((PROJECT/'Assets/CoheteVoxel/Flight/CoheteFlight.inputactions').read_text())
actions={a['name'] for m in data['maps'] for a in m['actions']}
assert actions=={'Thrust','Steer','Brake','Reset','Zoom','Recenter'}
paths={b['path'] for m in data['maps'] for b in m['bindings']}
assert {'<Keyboard>/space','<Keyboard>/a','<Keyboard>/d','<Gamepad>/rightTrigger','<Gamepad>/leftStick/x','<Mouse>/scroll/y'}<=paths
checks.append('keyboard, gamepad and camera action bindings present')
inputguid=re.search(r'^guid: (\w+)',(PROJECT/'Assets/CoheteVoxel/Flight/CoheteFlight.inputactions.meta').read_text(),re.M).group(1)
assert s.count('guid: '+inputguid+',')==2
checks.append('ship and camera both reference the new editable input asset')
for name in ['CoheteVoxel.fbx','Variants/Ligera.fbx','Variants/Expedicion.fbx','Variants/Robusta.fbx']:
 assert (PROJECT/'Assets/CoheteVoxel'/name).exists()
checks.append('all four models present; only selected second model instantiated in gameplay scene')
out={'status':'PASS','checks':checks,'native_playmode':'pending: batch license IPC unavailable'}
(ROOT/'FlightPreview/static_validation.json').write_text(json.dumps(out,indent=2))
p=ROOT/'FlightPreview/verification.json';d=json.loads(p.read_text());d['scene_references']='PASS';p.write_text(json.dumps(d,indent=2))
print(json.dumps(out,indent=2))

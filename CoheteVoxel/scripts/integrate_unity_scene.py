"""Preserve existing gameplay objects and add the chosen FBX to the saved Unity scene.
The Editor integration helper additionally verifies and creates the playable prefab.
"""
from pathlib import Path
import re, math, json, hashlib
ROOT=Path(__file__).resolve().parents[1]
PROJECT=ROOT.parent/'my-project'
path=PROJECT/'Assets/Escenas/SampleScene.unity'
s=path.read_text()
if 'Visual_Cohete_Voxel' in s:
    print('Scene already contains selected model');raise SystemExit(0)
parts=re.split(r'(?=^--- !u!)',s,flags=re.M)
docs={int(re.search(r'&(-?\d+)',p).group(1)):p for p in parts if p.startswith('---')}
def guid(p):return re.search(r'^guid: (\w+)',p.read_text(),re.M).group(1)
modelguid=guid(PROJECT/'Assets/CoheteVoxel/CoheteVoxel.fbx.meta')
actionsguid=guid(PROJECT/'Assets/CoheteVoxel/Flight/CoheteFlight.inputactions.meta')
oldguid='f700804cac24e080baafbfa15ffff5d8';naveguid='1a7081c20ae211ec089f5c68eb3b53b8'
# Keep the original object and its entire audio/controller/rigidbody graph.
p=docs[1448709922]
mod=f'''    - target: {{fileID: 919132149155446097, guid: {oldguid}, type: 3}}
      propertyPath: m_IsActive
      value: 0
      objectReference: {{fileID: 0}}
'''
p=p.replace('    m_RemovedComponents: []',mod+'    m_RemovedComponents: []');docs[1448709922]=p
p=docs[3371446626917799413]
entry=''
for fid in (9000000002,9000000011):
 entry+=f'''    - targetCorrespondingSourceObject: {{fileID: 4968216117887427370, guid: {naveguid}, type: 3}}
      insertIndex: -1
      addedObject: {{fileID: {fid}}}
'''
p=p.replace('    m_AddedComponents:',entry+'    m_AddedComponents:');docs[3371446626917799413]=p
p=docs[650614657].replace('fuerzaPropulsion: 20','fuerzaPropulsion: 28')
p=p.replace("  m_EditorClassIdentifier: '::'",'  m_EditorClassIdentifier: Assembly-CSharp::NaveController')
p+=f'  acciones: {{fileID: -944628639613478452, guid: {actionsguid}, type: 3}}\n  respuestaMotor: 0.18\n  velocidadHorizontalMaxima: 12\n  velocidadAscensoMaxima: 16\n  velocidadCaidaMaxima: 20\n  asistenciaFrenado: 2.2\n  respuestaDireccion: 5\n'
docs[650614657]=p
p=docs[650614658].replace('m_LinearDamping: 0.4','m_LinearDamping: 0.2').replace('m_AngularDamping: 3','m_AngularDamping: 0.6').replace('m_Constraints: 0','m_Constraints: 56');docs[650614658]=p
p=docs[330585548].replace('Assembly-CSharp::CameraFollow','Assembly-CSharp::CameraController').replace('offset: {x: 0, y: 0, z: -10}','offset: {x: 0, y: 2.5, z: -12}')
p+=f'  centroVisual: {{x: 0, y: 1.355, z: 0}}\n  suavizado: 0.18\n  anticipacion: 0.22\n  anticipacionMaxima: 2.5\n  limitesDistancia: {{x: 8, y: 22}}\n  acciones: {{fileID: -944628639613478452, guid: {actionsguid}, type: 3}}\n';docs[330585548]=p
p=docs[330585545].replace('field of view: 60','field of view: 58').replace('near clip plane: 0.3','near clip plane: 0.1');docs[330585545]=p
angle=math.atan2(2.5,12);qx=math.sin(angle/2);qw=math.cos(angle/2)
p=docs[330585546]
p=re.sub(r'  m_LocalPosition: .*','  m_LocalPosition: {x: 0, y: 5.855, z: -12}',p)
p=re.sub(r'  m_LocalRotation: .*',f'  m_LocalRotation: {{x: {qx:.9f}, y: 0, z: 0, w: {qw:.9f}}}',p);docs[330585546]=p
new='''--- !u!1001 &9000000001
PrefabInstance:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {fileID: 31975284}
    m_Modifications:
'''
values={'m_LocalPosition.x':-.035,'m_LocalPosition.y':-.85,'m_LocalPosition.z':-.035,'m_LocalRotation.x':-.707106781,'m_LocalRotation.y':0,'m_LocalRotation.z':0,'m_LocalRotation.w':.707106781}
for prop,val in values.items():
 new+=f'''    - target: {{fileID: -8679921383154817045, guid: {modelguid}, type: 3}}
      propertyPath: {prop}
      value: {val}
      objectReference: {{fileID: 0}}
'''
new+=f'''    - target: {{fileID: 919132149155446097, guid: {modelguid}, type: 3}}
      propertyPath: m_Name
      value: Visual_Cohete_Voxel
      objectReference: {{fileID: 0}}
    m_RemovedComponents: []
    m_RemovedGameObjects: []
    m_AddedGameObjects: []
    m_AddedComponents: []
  m_SourcePrefab: {{fileID: 100100000, guid: {modelguid}, type: 3}}
--- !u!4 &9000000002 stripped
Transform:
  m_CorrespondingSourceObject: {{fileID: -8679921383154817045, guid: {modelguid}, type: 3}}
  m_PrefabInstance: {{fileID: 9000000001}}
  m_PrefabAsset: {{fileID: 0}}
--- !u!1 &9000000010
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: 9000000011}}
'''
for i in range(6):new+=f'  - component: {{fileID: {9000000100+i}}}\n'
new+='''  m_Layer: 0
  m_Name: FlightColliders
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &9000000011
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 9000000010}
  serializedVersion: 2
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: 31975284}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
'''
boxes=[((0,.80,0),(1.05,2.50,1.05)),((0,2.33,0),(.75,.56,.75)),((0,2.80,0),(.4,.4,.4)),((0,-.28,0),(1.89,.72,.12)),((0,-.28,0),(.12,.72,1.89)),((0,-.71,0),(.77,.28,.77))]
for i,(center,size) in enumerate(boxes):
 def vec(v):return '{x: %g, y: %g, z: %g}'%v
 new+=f'''--- !u!65 &{9000000100+i}
BoxCollider:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 9000000010}}
  m_Material: {{fileID: 0}}
  m_IncludeLayers:
    serializedVersion: 2
    m_Bits: 0
  m_ExcludeLayers:
    serializedVersion: 2
    m_Bits: 0
  m_LayerOverridePriority: 0
  m_IsTrigger: 0
  m_ProvidesContacts: 0
  m_Enabled: 1
  serializedVersion: 3
  m_Size: {vec(size)}
  m_Center: {vec(center)}
'''
assembled=''.join(docs.get(int(re.search(r'&(-?\d+)',p).group(1)),p) if p.startswith('---') else p for p in parts)
assembled=assembled.replace('--- !u!1660057539 &9223372036854775807',new+'--- !u!1660057539 &9223372036854775807')
ids=re.findall(r'^--- !u!\d+ &(-?\d+)',assembled,re.M);assert len(ids)==len(set(ids)), 'duplicate IDs'
assert oldguid in assembled and 'm_Resource: {fileID: 8300000' in assembled
assert assembled.count('guid: fa9bb7635b9305aec9dbf3e2ba3deb9c,')==1
path.write_text(assembled)
report={'status':'SAVED','scene':str(path.relative_to(PROJECT)),'selected':'02_Actual','gameplay_root_preserved':True,'original_audio_preserved':True,'old_visual_disabled':True,'new_visual_parent':31975284,'compound_colliders':6,'native_unity_validation':'pending editor import; batch license service inaccessible'}
(PROJECT/'Assets/CoheteVoxel/Flight/scene_integration_report.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report))

"""Serialize six ready-to-use convex MeshColliders using Unity's unit-cube mesh.
Editor setup replaces the built-in mesh with an equivalent reproducible 8-vertex asset.
"""
from pathlib import Path
import re
ROOT=Path(__file__).resolve().parents[1];PROJECT=ROOT.parent/'my-project'
names=['Casco','Hombro','Nariz','Aletas_X','Aletas_Z','Base_Motores']
for asset in [PROJECT/'Assets/Escenas/SampleScene.unity',PROJECT/'Assets/CoheteVoxel/Flight/CoheteJugador.prefab']:
 parts=re.split(r'(?=^--- !u!)',asset.read_text(),flags=re.M)
 root=next(p for p in parts if p.startswith('--- !u!1 ') and '  m_Name: FlightColliders\n' in p)
 owner=int(re.search(r'&(-?\d+)',root).group(1))
 if 'm_Name: Convex_Casco' in asset.read_text():continue
 templates=[];legacy=set()
 for p in parts:
  if p.startswith('--- !u!64 ') and f'm_GameObject: {{fileID: {owner}}}' in p:legacy.add(int(re.search(r'&(-?\d+)',p).group(1)))
  if p.startswith('--- !u!65 ') and f'm_GameObject: {{fileID: {owner}}}' in p:
   def vec(key):return tuple(float(x) for x in re.search(key+r': \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',p).groups())
   templates.append((vec('m_Center'),vec('m_Size')))
 assert len(templates)==6
 out=[]
 for p in parts:
  if p.startswith('---') and int(re.search(r'&(-?\d+)',p).group(1)) in legacy:continue
  if p.startswith('--- !u!1 ') and '  m_Name: FlightColliders\n' in p:
   p=re.sub(r'^  - component: \{fileID: ('+'|'.join(map(str,legacy))+r')\}\n','',p,flags=re.M) if legacy else p
  if p.startswith('--- !u!4 ') and f'm_GameObject: {{fileID: {owner}}}' in p:
   assert '  m_Children: []' in p
   p=p.replace('  m_Children: []','  m_Children:\n'+''.join('  - {fileID: %d}\n'%(9200000001+i*3) for i in range(6)).rstrip())
  if p.startswith('--- !u!65 ') and f'm_GameObject: {{fileID: {owner}}}' in p:p=p.replace('m_Enabled: 1','m_Enabled: 0')
  if p.startswith('--- !u!54 '):p=re.sub(r'm_CollisionDetection: \d+','m_CollisionDetection: 3',p)
  out.append(p)
 extra=''
 def vec(v):return '{x: %g, y: %g, z: %g}'%v
 for i,((center,size),name) in enumerate(zip(templates,names)):
  go=9200000000+i*3;tr=go+1;collider=go+2
  extra+=f'''--- !u!1 &{go}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {tr}}}
  - component: {{fileID: {collider}}}
  m_Layer: 0
  m_Name: Convex_{name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &{tr}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {vec(center)}
  m_LocalScale: {vec(size)}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: {int(re.search(r'&(-?\d+)',next(p for p in parts if p.startswith('--- !u!4 ') and f'm_GameObject: {{fileID: {owner}}}' in p)).group(1))}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!64 &{collider}
MeshCollider:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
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
  serializedVersion: 5
  m_Convex: 1
  m_CookingOptions: 30
  m_Mesh: {{fileID: 10202, guid: 0000000000000000e000000000000000, type: 0}}
'''
 text=''.join(out)
 if '--- !u!1660057539' in text:text=text.replace('--- !u!1660057539',extra+'--- !u!1660057539')
 else:text+=extra
 asset.write_text(text)
 print('Saved six convex hulls:',asset.name)

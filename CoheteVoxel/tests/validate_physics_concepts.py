from pathlib import Path
from collections import Counter
import re,json,math
ROOT=Path(__file__).resolve().parents[1];PROJECT=ROOT.parent/'my-project'
reports=[]
for asset in [PROJECT/'Assets/Escenas/SampleScene.unity',PROJECT/'Assets/CoheteVoxel/Flight/CoheteJugador.prefab']:
 parts=re.split(r'(?=^--- !u!)',asset.read_text(),flags=re.M)
 docs={int(re.search(r'&(-?\d+)',p).group(1)):p for p in parts if p.startswith('---')}
 root=next(p for p in docs.values() if p.startswith('--- !u!1 ') and '  m_Name: FlightColliders\n' in p)
 owner=int(re.search(r'&(-?\d+)',root).group(1))
 transforms={int(re.search(r'm_GameObject: \{fileID: (\d+)\}',p).group(1)):p for p in docs.values() if p.startswith('--- !u!4 ') and 'm_GameObject:' in p}
 boxes=[p for p in docs.values() if p.startswith('--- !u!65 ') and f'm_GameObject: {{fileID: {owner}}}' in p]
 assert len(boxes)==6 and all('m_Enabled: 0' in p for p in boxes)
 hulls=[p for p in docs.values() if p.startswith('--- !u!64 ')]
 assert len(hulls)==6
 for h in hulls:
  assert 'm_Convex: 1' in h and 'm_Enabled: 1' in h and 'm_IsTrigger: 0' in h
  assert 'm_Mesh: {fileID: 0}' not in h
  go=int(re.search(r'm_GameObject: \{fileID: (\d+)\}',h).group(1));t=transforms[go]
  assert re.search(r'm_LocalRotation: \{x: 0, y: 0, z: 0, w: 1\}',t)
  assert 'm_Name: Convex_' in docs[go]
 bodies=[p for p in docs.values() if p.startswith('--- !u!54 ')]
 assert len(bodies)==1
 body=bodies[0]
 assert 'm_Constraints: 122' in body and 'm_CollisionDetection: 3' in body
 assert 'm_LinearDamping: 0.2' in body and 'm_AngularDamping: 0.6' in body
 reports.append({'asset':str(asset.relative_to(PROJECT)),'convex_mesh_colliders':6,'disabled_box_templates':6,'single_rigidbody':True,'constraints':122,'linear_damping':.2,'angular_damping':.6,'ccd':'ContinuousSpeculative'})
# Verify the actual mesh factory topology, rather than a separate imitation.
s=(PROJECT/'Assets/Scripts/RocketConvexColliders.cs').read_text()
tri=[int(v) for v in re.findall(r'\d+',re.search(r'BoxTriangles = \{(.*?)\};',s,re.S).group(1))]
verts=[tuple((-.5 if sign=='-' else .5) for sign in signs) for signs in re.findall(r'new Vector3\((-?)e.x,(-?)e.y,(-?)e.z\)',s)]
assert len(verts)==8 and len(tri)==36
edges=Counter();vol=0
for i in range(0,len(tri),3):
 a,b,c=tri[i:i+3]
 for x,y in [(a,b),(b,c),(c,a)]:edges[tuple(sorted((x,y)))]+=1
 va,vb,vc=verts[a],verts[b],verts[c]
 cross=(vb[1]*vc[2]-vb[2]*vc[1],vb[2]*vc[0]-vb[0]*vc[2],vb[0]*vc[1]-vb[1]*vc[0])
 vol+=sum(x*y for x,y in zip(va,cross))/6
assert all(count==2 for count in edges.values()) and abs(vol-1)<1e-9
controller=(PROJECT/'Assets/Scripts/NaveController.cs').read_text()
assert not re.search(r'rb\.(?:linearDamping|angularDamping)\s*=',controller)
assert 'RocketConvexColliders.Ensure(transform)' in controller
report={'status':'PASS','assets':reports,'factory':{'vertices':8,'triangles':12,'closed_manifold':True,'volume_m3':vol},'damping_owned_by_inspector':True,'native_editor_import':'pending unless physics_concepts_report.json exists'}
(ROOT/'FlightPreview/physics_concepts_validation.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))

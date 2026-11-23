"""Exact occupancy symmetry, component pairs, and collider mass properties."""
from pathlib import Path
import importlib.util,json,re
ROOT=Path(__file__).resolve().parents[1];PROJECT=ROOT.parent/'my-project'
cfg=json.loads((ROOT/'variantes/02_Actual/config.json').read_text())
spec=importlib.util.spec_from_file_location('shapes',ROOT/'scripts/variant_shapes.py');mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod)
cells,_=mod.build(cfg);occupied=set(cells)
missingx=sum((-x,y,z) not in occupied for x,y,z in occupied)
missingdepth=sum((x,-y,z) not in occupied for x,y,z in occupied)
assert missingx==missingdepth==0
pairs=[]
def check(a,b,axis):
 sa={p for p,v in cells.items() if v[0]==a};sb={p for p,v in cells.items() if v[0]==b}
 mirrored={tuple(-v if i==axis else v for i,v in enumerate(p)) for p in sa}
 assert mirrored==sb,(a,b,len(mirrored-sb),len(sb-mirrored))
 pairs.append(a+' / '+b)
for prefix in ['10_Booster_','11_Nozzle_','12_Core_']:
 for a,b,axis in [('FL','FR',0),('RL','RR',0),('FL','RL',1),('FR','RR',1)]:check(prefix+a,prefix+b,axis)
for a,b,axis in [('Left','Right',0),('Front','Rear',1)]:check('20_Fin_'+a,'20_Fin_'+b,axis)
scene=PROJECT/'Assets/Escenas/SampleScene.unity';blocks=re.split(r'(?=^--- !u!)',scene.read_text(),flags=re.M)
root=next(b for b in blocks if b.startswith('--- !u!1 ') and '  m_Name: FlightColliders\n' in b)
rootid=int(re.search(r'&(-?\d+)',root).group(1));boxes=[]
for b in blocks:
 if b.startswith('--- !u!65') and f'm_GameObject: {{fileID: {rootid}}}' in b:
  def vec(name):return tuple(float(v) for v in re.search(name+r': \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',b).groups())
  boxes.append((vec('m_Center'),vec('m_Size')))
assert len(boxes)==6
vols=[s[0]*s[1]*s[2] for c,s in boxes];total=sum(vols)
com=[sum(c[i]*v for (c,s),v in zip(boxes,vols))/total for i in range(3)];inertia=[0.,0.,0.]
for (c,s),v in zip(boxes,vols):
 mass=1.5*v/total;d=[c[i]-com[i] for i in range(3)]
 for i in range(3):
  j,k=[n for n in range(3) if n!=i]
  inertia[i]+=mass*((s[j]**2+s[k]**2)/12+d[j]**2+d[k]**2)
assert abs(com[0])+abs(com[2])<1e-12 and abs(inertia[0]-inertia[2])<1e-12
report={'status':'PASS','occupied_voxels':len(cells),'unpaired_geometry_voxels_x':missingx,'unpaired_geometry_voxels_depth':missingdepth,'matched_component_pairs':pairs,'center_of_mass':com,'inertia_diagonal':inertia,'collider_count':len(boxes),'note':'Exact procedural geometry and analytic rigid-body properties; native-cycle test has its own report.'}
(ROOT/'FlightPreview/geometric_balance_report.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report,indent=2))

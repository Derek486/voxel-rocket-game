"""Compile actual Unity scripts, execute shared motor checks and validate asset references locally."""
from pathlib import Path
import subprocess,json,sys
ROOT=Path(__file__).resolve().parents[1];PROJECT=ROOT.parent/'my-project'
version=(PROJECT/'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split(': ',1)[1]
EDITOR=Path.home()/'Unity/Hub/Editor'/version/'Editor/Data'
OUT=ROOT/'FlightPreview';OUT.mkdir(exist_ok=True)
refs={p.name:p for p in list((EDITOR/'Managed').glob('*.dll'))+list((EDITOR/'Managed/UnityEngine').glob('*.dll'))}
refs['netstandard']=EDITOR/'MonoBleedingEdge/lib/mono/4.8-api/Facades/netstandard.dll'
refs['input']=PROJECT/'Library/ScriptAssemblies/Unity.InputSystem.dll'
files=list((PROJECT/'Assets/Scripts').glob('*.cs'))+list((PROJECT/'Assets/CoheteVoxel/Editor').glob('*.cs'))
compiler=EDITOR/'MonoBleedingEdge/bin/mcs';mono=EDITOR/'MonoBleedingEdge/bin/mono'
r=subprocess.run([str(compiler),'-target:library','-out:/tmp/RocketFlightIntegration.dll']+['-r:'+str(p) for p in refs.values()]+[str(p) for p in files],capture_output=True,text=True)
(OUT/'compile.log').write_text('exit_code='+str(r.returncode)+'\n'+r.stdout+r.stderr)
print('Unity assemblies compile:',r.returncode,r.stdout,r.stderr);r.check_returncode()
subprocess.run([str(compiler),'-out:/tmp/FlightMotorChecks.exe',str(PROJECT/'Assets/Scripts/RocketFlightDynamics.cs'),str(ROOT/'tests/FlightMotorChecks.cs')],check=True)
r=subprocess.run([str(mono),'/tmp/FlightMotorChecks.exe'],capture_output=True,text=True)
(OUT/'motor_checks.log').write_text(r.stdout+r.stderr);print(r.stdout);r.check_returncode()
# Run the real production probe math against Unity's managed value types.
import shutil
probe_dir=Path('/tmp/rocket-ground-probe-tests');probe_dir.mkdir(exist_ok=True)
for assembly in ('UnityEngine.CoreModule.dll','UnityEngine.ScriptingModule.dll'):
    path=EDITOR/'Managed/UnityEngine'/assembly
    if path.exists():shutil.copy2(path,probe_dir/assembly)
subprocess.run([str(compiler),'-out:'+str(probe_dir/'GroundProbeChecks.exe'),'-r:'+str(probe_dir/'UnityEngine.CoreModule.dll'),'-r:'+str(refs['netstandard']),str(PROJECT/'Assets/Scripts/RocketGroundProbeMath.cs'),str(ROOT/'tests/GroundProbeChecks.cs')],check=True)
probe=subprocess.run([str(mono),str(probe_dir/'GroundProbeChecks.exe')],capture_output=True,text=True)
(OUT/'ground_probe_checks.log').write_text(probe.stdout+probe.stderr);print(probe.stdout);probe.check_returncode()
subprocess.run([sys.executable,str(ROOT/'tests/validate_unity_integration.py')],check=True)
subprocess.run([sys.executable,str(ROOT/'tests/audit_vertical_geometry.py')],check=True)
subprocess.run([sys.executable,str(ROOT/'tests/validate_physics_concepts.py')],check=True)
subprocess.run([sys.executable,str(ROOT/'tests/validate_powered_flight.py')],check=True)
print('CHECKS_PASS. Native Unity play-mode validation requires a licensed editor instance.')

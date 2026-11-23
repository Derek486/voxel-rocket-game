from pathlib import Path
import re,json
ROOT=Path(__file__).resolve().parents[1];PROJECT=ROOT.parent/'my-project'
s=(PROJECT/'Assets/Scripts/NaveController.cs').read_text()
assert 'rb.AddForceAtPosition(' in s and 'rb.AddTorque(' not in s
assert 'rb.isKinematic = false; rb.useGravity = true;' in s
assert 'RocketFlightDynamics.PoweredSteering(' in s
assert 'RocketGroundProbeMath.WorldBounds(formasSuelo[index],transform.lossyScale,rb.position,rb.rotation)' in s
assert 'Physics.RaycastNonAlloc' in s and 'hit.collider.attachedRigidbody!=rb' in s
assert 'solicitudMotor * (1-Mathf.Clamp01(solicitudFreno))' in s
assert 'rb.AddForce(-rb.linearVelocity' not in s
assert 'RocketThrusterEffects(transform, puntosEmpuje)' in s
reports=[]
for asset in [PROJECT/'Assets/Escenas/SampleScene.unity',PROJECT/'Assets/CoheteVoxel/Flight/CoheteJugador.prefab']:
 text=asset.read_text()
 body=next(p for p in re.split(r'(?=^--- !u!)',text,flags=re.M) if p.startswith('--- !u!54'))
 assert int(re.search(r'm_Constraints: (\d+)',body).group(1)) & 4 == 0
 assert 'm_UseGravity: 1' in body and 'm_IsKinematic: 0' in body and 'm_CollisionDetection: 3' in body
 assert 'diferenciaEmpuje: 0.65' in text and 'distanciaSuelo: 0.06' in text
 assert 'asistenciaFrenado:' not in text and 'fuerzaRotacion:' not in text
 reports.append({'asset':str(asset.relative_to(PROJECT)),'gravity':True,'dynamic':True,'differential_thrust':.65,'ground_clearance_m':.06})
gravity=(PROJECT/'ProjectSettings/DynamicsManager.asset').read_text()
assert 'm_Gravity: {x: 0, y: -9.81, z: 0}' in gravity
report={'status':'PASS','actuation':'four off-center AddForceAtPosition forces; no direct torque servo','input_gate':'airborne and powered','cutoff':'S/LT reduces requested thrust, without artificial braking force','assets':reports,'native_physics':'new regression queued in licensed editor; see balance_report.json and its revision'}
(ROOT/'FlightPreview/powered_flight_static_validation.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))

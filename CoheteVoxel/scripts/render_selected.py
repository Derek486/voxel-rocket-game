import bpy
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'FlightPreview';OUT.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'variantes/02_Actual/CoheteVoxel.blend'))
scene=bpy.context.scene;scene.camera=bpy.data.objects['Camera_isometrica']
scene.render.resolution_x=1000;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.cycles.samples=48;scene.render.filepath=str(OUT/'cohete_jugador.png')
bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'CoheteJugador.blend'))
print('SELECTED_RENDER_OK')

"""Usage: blender -b --factory-startup --disable-autoexec -P convert.py -- path/to/models"""
import bpy, sys
from mathutils import Vector
from pathlib import Path

target = Path(__file__).resolve().parent
for model in sorted(Path(sys.argv[-1]).resolve().glob("[0-9][0-9]_*.blend")):
    name = model.stem
    bpy.ops.wm.open_mainfile(filepath=str(model), load_ui=False, use_scripts=False)
    bpy.ops.object.select_all(action='DESELECT')
    meshes = [o for o in bpy.context.scene.objects if o.type in {'MESH', 'FONT','CURVE'} and not o.hide_render]
    for o in meshes:
        o.hide_set(False)
        o.hide_select = False
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.convert(target='MESH')
    bpy.ops.object.join()
    obj = bpy.context.object
    transform = obj.matrix_world.copy()
    obj.parent = None
    obj.matrix_world = transform
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    lo, hi = Vector(obj.bound_box[0]), Vector(obj.bound_box[6])
    obj.data.transform(__import__('mathutils').Matrix.Translation(-Vector(((lo.x+hi.x)*.5,(lo.y+hi.y)*.5,lo.z))))
    obj.name = name
    bpy.ops.object.material_slot_remove_unused()
    # Remove coplanar subdivision before reducing the dense, small fillets.
    def count():
        obj.data.calc_loop_triangles()
        return len(obj.data.loop_triangles)
    before=count()
    if before>65000:
        mod = obj.modifiers.new('Planar details', 'DECIMATE')
        mod.decimate_type='DISSOLVE'
        mod.delimit={'MATERIAL','SHARP','UV'}
        mod.angle_limit=.019
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if count()>96000:
        mod=obj.modifiers.new('Runtime bevels','DECIMATE')
        mod.ratio=max(.43,96000/count())
        bpy.ops.object.modifier_apply(modifier=mod.name)
    print('MESH',name,before,count(),tuple(round(x,3) for x in obj.dimensions),flush=True)
    bpy.ops.export_scene.gltf(filepath=str(target/(name+'.glb')),export_format='GLB',use_selection=True,
        export_cameras=False,export_lights=False,export_animations=False,export_yup=True,export_apply=True)

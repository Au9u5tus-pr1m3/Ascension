"""The Ark as a desk model for Noah's room, thinned out from its real outside. Kept in cabin_ship.npz. Run: bl.sh cabin_ship.py"""
import bpy, numpy as np, os
HERE = os.path.dirname(os.path.abspath(__file__)); G = os.path.join(HERE, '..', 'assets', 'models', 'ext'); LEN = .74; out = {}; P = []
for f, share in (('ark_hull', .075), ('ark_prows', .075), ('ark_engines', .11)):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=os.path.join(G, f + '.glb')); ob = [o for o in bpy.data.objects if o.type == 'MESH']; bpy.ops.object.select_all(action='DESELECT')
    for o in ob: o.select_set(True)
    bpy.context.view_layer.objects.active = ob[0]; bpy.ops.object.join() if len(ob) > 1 else None; o = bpy.context.view_layer.objects.active; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    w = o.modifiers.new('w', 'WELD'); w.merge_threshold = .05; d = o.modifiers.new('d', 'DECIMATE'); d.ratio = share; d.use_collapse_triangulate = True; e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = e.to_mesh(); me.calc_loop_triangles(); V = np.array([v.co[:] for v in me.vertices]); T = np.array([t.vertices[:] for t in me.loop_triangles]); names = [m.name if m else '' for m in o.data.materials]; M = np.array([('glow' in names[min(t.material_index, len(names) - 1)]) if names else False for t in me.loop_triangles]); P.append((f, V, T, M)); print(f, len(T), flush=True)
lo = np.min([p[1].min(0) for p in P], 0); hi = np.max([p[1].max(0) for p in P], 0); k = LEN / (hi - lo)[1]; mid = (lo + hi) / 2
for f, V, T, M in P: V = (V - mid) * k; out[f + '_V'] = np.stack([V[:, 0], V[:, 2], -V[:, 1]], 1).astype(np.float32); out[f + '_T'] = T.astype(np.int32); out[f + '_G'] = M
np.savez_compressed(os.path.join(HERE, 'cabin_ship.npz'), **out); print('size', ((hi - lo) * k).round(3), os.path.getsize(os.path.join(HERE, 'cabin_ship.npz')))

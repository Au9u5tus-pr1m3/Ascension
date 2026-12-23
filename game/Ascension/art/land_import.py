"""Writes the .import files for the landing's pictures and models, so Godot reads each one the right way the first time. Run after making any of them."""
import os, glob, re
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets'); T = A + '/textures/land/'; n = 0
def put(f, imp, typ, par):
    global n; p = f + '.import'; rel = os.path.relpath(f, A + '/..')
    if not os.path.exists(p): open(p, 'w').write(f'[remap]\n\nimporter="{imp}"\ntype="{typ}"\n\n[deps]\n\nsource_file="res://{rel}"\n\n[params]\n\n' + ''.join(f'{k}={v}\n' for k, v in par.items())); n += 1; return
    s = open(p).read(); o = s
    for k, v in par.items(): s = re.sub(rf'^{re.escape(k)}=.*$', f'{k}={v}', s, flags=re.M) if re.search(rf'^{re.escape(k)}=', s, re.M) else s.rstrip('\n') + f'\n{k}={v}\n'
    if s != o: open(p, 'w').write(s); n += 1
def sheet(name, across, down, fine='true', threed=False): put(T + name, '3d_texture' if threed else '2d_array_texture', 'CompressedTexture3D' if threed else 'CompressedTexture2DArray', {'compress/mode': 2, 'compress/high_quality': fine, 'compress/hdr_compression': 1, 'compress/channel_pack': 0, 'mipmaps/generate': 'true', 'mipmaps/limit': -1, 'slices/horizontal': across, 'slices/vertical': down})
for f, a, d in (('living_a.jpg', 4, 2), ('living_n.jpg', 4, 2), ('ice_a.jpg', 2, 2), ('ice_n.jpg', 2, 2), ('ember_a.jpg', 2, 2), ('ember_n.jpg', 2, 2), ('waves_d.jpg', 8, 8), ('waves_s.jpg', 8, 8)):
    if os.path.exists(T + f): sheet(f, a, d)
if os.path.exists(T + 'cloud3.jpg'): sheet('cloud3.jpg', 16, 8, threed=True)
for f in glob.glob(T + '*.png'): nm = f.endswith('_n.png'); put(f, 'texture', 'CompressedTexture2D', {'compress/mode': 2, 'compress/high_quality': 'false' if nm else 'true', 'compress/normal_map': 1 if nm else 2, 'mipmaps/generate': 'true', 'detect_3d/compress_to': 0})
for f in glob.glob(A + '/models/land/*.glb'): put(f, 'scene', 'PackedScene', {'meshes/ensure_tangents': 'false', 'meshes/generate_lods': 'true', 'meshes/create_shadow_meshes': 'true', 'meshes/light_baking': '0', 'meshes/force_disable_compression': 'false', 'animation/import': 'false'})
print('landing import files written or changed:', n)

"""Writes .import files with the right flags before Godot sees a new asset, so nothing is imported twice."""
import os,glob,re
G='/home/claude/ascension/game/Ascension/assets/'; n=0
SC={'meshes/ensure_tangents':'false','meshes/generate_lods':'true','meshes/create_shadow_meshes':'true','meshes/light_baking':'0','meshes/force_disable_compression':'false','animation/import':'false'}
def put(f,imp,typ,par):
    global n; p=f+'.import'
    if not os.path.exists(p): open(p,'w').write(f'[remap]\n\nimporter="{imp}"\ntype="{typ}"\n\n[deps]\n\nsource_file="res://{os.path.relpath(f,G+"..")}"\n\n[params]\n\n'+''.join(f'{k}={v}\n' for k,v in par.items())); n+=1; return
    s=open(p).read(); o=s
    for k,v in par.items(): s=re.sub(rf'^{re.escape(k)}=.*$',f'{k}={v}',s,flags=re.M) if re.search(rf'^{re.escape(k)}=',s,re.M) else s.rstrip('\n')+f'\n{k}={v}\n'
    if s!=o: open(p,'w').write(s); n+=1
for f in glob.glob(G+'models/ark/*.glb')+glob.glob(G+'models/ext/*.glb'): put(f,'scene','PackedScene',SC)
for f in glob.glob(G+'models/casters/*.glb'): put(f,'scene','PackedScene',{**SC,'meshes/generate_lods':'false','meshes/create_shadow_meshes':'false'})      # drawn into shadows only (art/casters.py)
for f in glob.glob(G+'textures/*.png'): nm='_n.png' in f; put(f,'texture','CompressedTexture2D',{'compress/mode':'2','compress/high_quality':'false' if nm else 'true','compress/normal_map':'1' if nm else '2','mipmaps/generate':'true','detect_3d/compress_to':'0'})
print('import files written or fixed:',n)

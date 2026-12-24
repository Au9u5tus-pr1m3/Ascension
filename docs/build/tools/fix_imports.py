import glob,re,sys
root='/home/claude/ascension/game/Ascension/assets/'
n=0
for f in glob.glob(root+'textures/*.png.import'):
    s=open(f).read(); o=s; nm='_n.png' in f
    for k,v in {'compress/mode':'2','compress/high_quality':'false' if nm else 'true','compress/normal_map':'1' if nm else '2','mipmaps/generate':'true','detect_3d/compress_to':'0'}.items(): s=re.sub(rf'^{re.escape(k)}=.*$',f'{k}={v}',s,flags=re.M)
    if s!=o: open(f,'w').write(s); n+=1
for f in glob.glob(root+'models/ark/*.glb.import')+glob.glob(root+'models/ext/*.glb.import'):
    s=open(f).read(); o=s
    for k,v in {'meshes/ensure_tangents':'false','meshes/light_baking':'0','meshes/create_shadow_meshes':'true','meshes/generate_lods':'true','animation/import':'false'}.items(): s=re.sub(rf'^{re.escape(k)}=.*$',f'{k}={v}',s,flags=re.M)
    if s!=o: open(f,'w').write(s); n+=1
print('patched',n)

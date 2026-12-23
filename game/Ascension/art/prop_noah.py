"""Noah himself: body, bones, silver, gold, brows and eyes, and the textures of his skin. No Blender needed: python3 prop_noah.py [texture size] [model|skin|all]
Shape: MakeHuman base mesh (CC0), fitted to the three pictures in concepts/noah, then sculpted in art/noah. Writes assets/models/props/noah.glb and assets/textures/noah_*."""
import sys,os,time
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'noah'))
if __name__=='__main__':
    t=time.time(); size=int(sys.argv[1]) if len(sys.argv)>1 else 4096; what=sys.argv[2] if len(sys.argv)>2 else 'all'; import export,bake
    G=os.environ.get('GAME',os.path.join(os.path.dirname(os.path.abspath(__file__)),'..')); os.makedirs(G+'/assets/models/props',exist_ok=True); os.makedirs(G+'/assets/textures',exist_ok=True)
    B,parts=export.assemble(G+'/assets/models/props/noah.glb'); print('model %.0f s'%(time.time()-t))
    if what!='model': bake.skin(parts,'noah_skin_head',size,B,'head',''); bake.skin(parts,'noah_skin_body',size,B,'body','')
    print('all %.0f s'%(time.time()-t))

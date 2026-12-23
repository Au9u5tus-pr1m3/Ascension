"""Noah himself: body, bones, silver, gold, lashes and eyes, and the textures of his skin. No Blender needed: python3 prop_noah.py [texture size] [all|model|head|body]
Shape: MakeHuman base mesh (CC0), fitted to the three pictures in concepts/noah, then sculpted in art/noah. Writes assets/models/props/noah.glb and assets/textures/noah/*.
The sheets at 4096 take a minute or two each. Where one call may not last that long (Praj's PC), call it three times: model, then head, then body. What one step leaves for the next lies in $NOAH_STATE (default /tmp/noah_state.pkl)."""
import sys,os,time,pickle
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'noah'))
if __name__=='__main__':
    t=time.time(); size=int(sys.argv[1]) if len(sys.argv)>1 else 4096; what=sys.argv[2] if len(sys.argv)>2 else 'all'; import numpy as np, export,skin
    G=os.environ.get('GAME',os.path.join(os.path.dirname(os.path.abspath(__file__)),'..')); os.makedirs(G+'/assets/models/props',exist_ok=True); os.makedirs(G+'/assets/textures',exist_ok=True); state=os.environ.get('NOAH_STATE','/tmp/noah_state.pkl')
    def keep(B,parts): pickle.dump(({k:(B[k].astype(np.float32) if k in('W','flow','down','down_f') else B[k]) for k in('R','N','inside','flow','g','W','down','down_f','cs','lids','Y','sc','sn','loops','port','veins','rim') if k in B},parts),open(state,'wb'))
    if what in('all','model'): B,parts=export.assemble(G+'/assets/models/props/noah.glb'); print('model %.0f s'%(time.time()-t)); (keep(B,parts) if what=='model' else None)
    else: B,parts=pickle.load(open(state,'rb'))
    if what in('all','head'): skin.tile(); skin.dress(parts,'noah_skin_head',size,B,'head'); (keep(B,parts) if what=='head' else None)
    if what in('all','body'): skin.dress(parts,'noah_skin_body',size,B,'body')
    print(what,'%.0f s'%(time.time()-t))

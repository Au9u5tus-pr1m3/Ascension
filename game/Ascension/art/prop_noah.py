"""Noah himself: body, bones, gold, lashes and eyes, and the sheets of his skin. No Blender needed: python3 prop_noah.py [all|model|head|body]
Shape: MakeHuman base mesh (CC0), brought to the bones and outlines of Praj's turnaround by art/noah/fit.py (what it found lies in fit.npz), then furrowed from the same picture (art/noah/fibre.py). Writes assets/models/props/noah.glb and assets/textures/noah/*.
Half a minute each for the model and the head, two for the body and 4 GB of memory. Where one call may not last that long (Praj's PC), call it three times: model, then head, then body. What one step leaves for the next lies in $NOAH_STATE (default /tmp/noah_state.pkl)."""
import sys,os,time,pickle
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'noah'))
if __name__=='__main__':
    t=time.time(); what=sys.argv[1] if len(sys.argv)>1 else 'all'; import fibre
    G=os.environ.get('GAME',os.path.join(os.path.dirname(os.path.abspath(__file__)),'..')); os.makedirs(G+'/assets/models/props',exist_ok=True); os.makedirs(G+'/assets/textures/noah',exist_ok=True); state=os.environ.get('NOAH_STATE','/tmp/noah_state.pkl')
    if what in('all','model'): B,parts=fibre.assemble(G+'/assets/models/props/noah.glb'); print('model %.0f s'%(time.time()-t)); (pickle.dump((B,parts),open(state,'wb'),4) if what=='model' else None)
    else: B,parts=pickle.load(open(state,'rb'))
    # his hands and face lie on the small sheet, which is fine enough; the body, forearms with it, on the large one
    if what in('all','head'): fibre.dress(parts,'noah_skin_head',2048,B,'head')
    if what in('all','body'): fibre.dress(parts,'noah_skin_body',4096,B,'body')
    print(what,'%.0f s'%(time.time()-t))

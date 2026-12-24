# is Praj playing right now? The game saves every 45 s in the ship; the film and the title show only in its log
import os,time,glob
D=os.path.expanduser('~')+'/mnt/Ascension/Claude Build/Saves/Ascension First Expedition'
t=time.time(); f=[D+'/save.json',D+'/save_before.json',D+'/settings.cfg']+glob.glob(D+'/logs/*')+glob.glob(D+'/vulkan/*')
a=min((t-os.path.getmtime(x),os.path.basename(x)) for x in f if os.path.exists(x)); size=sum(os.path.getsize(x) for x in glob.glob(D+'/vulkan/*'))
print(('PLAYING' if a[0]<240 else 'not playing'),f'last sign {a[0]/60:.0f} min ago ({a[1]}),','has started the new build' if size!=93797505 else 'has not started the new build yet')

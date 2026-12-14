import json, json5, glob, os, sys, shutil
VAN=sys.argv[1]; PROPS=sys.argv[2]; PD=sys.argv[3]; OUT=sys.argv[4]
os.makedirs(OUT+'/treegen',exist_ok=True)
docs={}
def get(file):
    if file not in docs:
        p = PROPS if file.endswith('treengenproperties.json') else os.path.join(VAN, os.path.basename(file))
        docs[file]=json5.load(open(p))
    return docs[file]
fails=[]
for f in sorted(glob.glob(PD+'/survival-worldgen-tree*.json')):
    for p in json.load(open(f)):
        d=get(p['file']); segs=p['path'].strip('/').split('/'); cur=d; ok=True
        for s in segs[:-1]:
            if isinstance(cur,list): s=int(s)
            elif s not in cur: ok=False; break
            cur=cur[s]
        last=segs[-1]
        if ok:
            if isinstance(cur,list): cur[int(last)]=p['value']
            elif last in cur: cur[last]=p['value']
            else: ok=False
        if not ok: fails.append((os.path.basename(p['file']),p['path']))
for file,d in docs.items():
    name=os.path.basename(file)
    dst = OUT+'/treengenproperties.json' if name=='treengenproperties.json' else OUT+'/treegen/'+name
    json.dump(d,open(dst,'w'),indent=1)
for f in os.listdir(VAN):
    if not os.path.exists(OUT+'/treegen/'+f): shutil.copy(os.path.join(VAN,f),OUT+'/treegen/'+f)
if not os.path.exists(OUT+'/treengenproperties.json'): shutil.copy(PROPS,OUT+'/treengenproperties.json')
print('FAILED patches (path not found, game would skip):')
for x in fails: print(' ',x)

import json5, math, random, sys, glob, os, statistics
TRANS=['identical','linear','linearnullify','linearreduce','linearincrease','quadratic','inverselinear','root','sinus','clampedpositivesinus','cosinus','smoothstep']
def lc(d):
    if isinstance(d,dict): return {k.lower():lc(v) for k,v in d.items()}
    if isinstance(d,list): return [lc(x) for x in d]
    return d
class NF:
    def __init__(s,avg=0,var=0,dist='uniform',offset=0):
        s.avg,s.var,s.dist,s.offset=avg,var,dist.lower(),offset
    @staticmethod
    def of(d,default):
        if d is None: return default
        if isinstance(d,(int,float)): return NF(d,0)
        return NF(d.get('avg',0),d.get('var',0),d.get('dist','uniform'),d.get('offset',0))
    def next(s,mul,r):
        R=r.random; d=s.dist
        if d=='uniform': n=R()-.5; return s.offset+mul*(s.avg+n*2*s.var)
        if d=='gaussian': n=(R()+R()+R())/3-.5; return s.offset+mul*(s.avg+n*2*s.var)
        if d=='narrowgaussian': n=sum(R() for _ in range(6))/6-.5; return s.offset+mul*(s.avg+n*2*s.var)
        if d=='invexp': return s.offset+mul*(s.avg+R()*R()*s.var)
        if d=='stronginvexp': return s.offset+mul*(s.avg+R()*R()*R()*s.var)
        if d=='strongerinvexp': return s.offset+mul*(s.avg+R()*R()*R()*R()*s.var)
        if d in('inversegaussian','narrowinversegaussian'):
            k=3 if d=='inversegaussian' else 6
            n=sum(R() for _ in range(k))/k; n=n-.5 if n>.5 else n+.5; n-=.5
            return s.offset+mul*(s.avg+2*n*s.var)
        if d=='triangle': n=(R()+R())/2-.5; return s.offset+mul*(s.avg+n*2*s.var)
        if d=='dirac': n=R()-.5; return s.offset+mul*(s.avg+n*2*s.var)
        raise Exception(d)
class EV:
    def __init__(s,t,f,mx=None): s.t,s.f,s.mx=t,f,mx
    @staticmethod
    def of(d,default):
        if d is None: return default
        return EV(d.get('transform','identical').lower(),d.get('factor',0),d.get('maxvalue'))
    def next(s,first,seq):
        if s.t is None: return 0
        f=s.f;t=s.t
        if t=='identical': v=first
        elif t=='linear': v=first+f*seq
        elif t=='inverselinear': v=first+1/(1+f*seq)
        elif t=='linearnullify': v=max(0,first+f*seq) if not f>0 else min(0,first+f*seq)
        elif t=='linearreduce': v=first-first/abs(first)*f*seq
        elif t=='linearincrease': v=first+first/abs(first)*f*seq
        elif t=='quadratic': v=first+math.copysign(1,f)*(f*seq)**2
        elif t=='root': v=first+math.sqrt(f*seq)
        elif t=='sinus': v=first+math.sin(f*seq)
        elif t=='clampedpositivesinus': v=first*min(5*abs(math.sin(f*seq)),1)
        elif t=='cosinus': v=first+math.cos(f*seq)
        elif t=='smoothstep': x=min(1,max(0,f*seq)); v=first+x*x*(3-2*x)
        if s.mx is not None: v=min(s.mx,v)
        return v
NOVAL=EV(None,0)
FIELDS=['widthmultiplier','widthloss','randomwidthloss','widthlosscurve','dieat','gravitydrag','anglevert','anglehori','branchwidthlossmul','anglevertevolve','anglehorievolve','nologs','branchstart','branchspacing','branchverticalangle','branchhorizontalangle','branchwidthmultiplier','branchwidthmultiplierevolve','branchquantity','branchquantityevolve','dx','dz','probability','segment']
def mkbranch(d,trunk):
    b={}
    b['widthmultiplier']=d.get('widthmultiplier',1.0)
    b['widthloss']=d.get('widthloss',0.05)
    b['randomwidthloss']=NF.of(d.get('randomwidthloss'),None) if d.get('randomwidthloss') else None
    b['widthlosscurve']=d.get('widthlosscurve',1.0)
    b['dieat']=NF.of(d.get('dieat'),NF(0.0002,0))
    b['gravitydrag']=d.get('gravitydrag',0.0)
    b['anglevert']=NF.of(d.get('anglevert'),NF(0,0))
    b['anglehori']=NF.of(d.get('anglehori'),NF(0,math.pi))
    b['branchwidthlossmul']=d.get('branchwidthlossmul',1.0)
    b['anglevertevolve']=EV.of(d.get('anglevertevolve'),EV('identical',0))
    b['anglehorievolve']=EV.of(d.get('anglehorievolve'),EV('identical',0))
    b['nologs']=d.get('nologs',False)
    b['branchstart']=NF.of(d.get('branchstart'),NF(0.7,0))
    b['branchspacing']=NF.of(d.get('branchspacing'),NF(0.3,0))
    b['branchverticalangle']=NF.of(d.get('branchverticalangle'),NF(0,math.pi))
    b['branchhorizontalangle']=NF.of(d.get('branchhorizontalangle'),NF(0,math.pi))
    b['branchwidthmultiplier']=NF.of(d.get('branchwidthmultiplier'),NF(0,0))
    b['branchwidthmultiplierevolve']=EV.of(d.get('branchwidthmultiplierevolve'),NOVAL)
    b['branchquantity']=NF.of(d.get('branchquantity'),NF(1,0))
    b['branchquantityevolve']=EV.of(d.get('branchquantityevolve'),NOVAL)
    b['dx']=d.get('dx',0.5); b['dz']=d.get('dz',0.5); b['probability']=d.get('probability',1.0); b['segment']=d.get('segment',0)
    b['inherit']=d.get('inherit')
    return b
def resolve(lst):
    for i in range(1,len(lst)):
        inh=lst[i]['inherit']
        if inh:
            src=lst[inh.get('from',0)]; skip=[x.lower() for x in inh.get('skip',[])]
            for f in FIELDS:
                if f not in skip: lst[i][f]=src[f]
    return lst
def load(path,scale=1.0):
    c=lc(json5.load(open(path)))
    cfg={'yoffset':c.get('yoffset',0),'sizemul':c.get('sizemultiplier',0),'sizevar':NF.of(c.get('sizevar'),NF(0,0)),
         'trunks':resolve([mkbranch(t,True) for t in c.get('trunks',[])]),
         'branches':resolve([mkbranch(t,False) for t in c.get('branches',[])]),
         'willow':str(c.get('genmode','')).lower()=='willow'}
    if scale!=1.0:
        # same rule as the mod: divide every trunk's widthloss (and randomWidthLoss) by the height factor
        # widthlossCurve < 1 shrinks the loss near the top; a smaller base loss can then never reach
        # zero and the trunk runs to the 5000-block cap. Such trees get a larger sizeMultiplier instead.
        # Those trunks get widthlossCurve 1 and a plain widthloss that gives the same trunk length at a
        # typical size (0.6), then the usual division. Same rule as the mod (see CurvedTrunkLoss there).
        t0=cfg['trunks'][0]
        if any(t['widthlosscurve']<1 for t in cfg['trunks']):
            L=t0['randomwidthloss'].avg if t0['randomwidthloss'] else t0['widthloss']
            cw0=0.6*cfg['sizemul']*t0['widthmultiplier']+cfg['sizevar'].avg
            n=trunk_steps(cw0,L,t0['widthlosscurve'],max(0,t0['dieat'].avg))
            if n>=5000: return cfg
            k=(cw0/n)/L
            for t in cfg['trunks']: t['widthlosscurve']=1.0
            scale=scale/k
        for t in cfg['trunks']:
            t['widthloss']=t['widthloss']/scale
            if t['randomwidthloss']: rw=t['randomwidthloss']; t['randomwidthloss']=NF(rw.avg/scale,rw.var/scale,rw.dist,rw.offset/scale)
    return cfg
def trunk_steps(cw,loss,curve,dieat):
    n=0
    while cw>0 and n<5000:
        n+=1; cw-=loss
        if curve+cw/20<1: loss*=curve+cw/20
        if cw<dieat: break
    return n
def wl(b,r): return b['randomwidthloss'].next(1,r) if b['randomwidthloss'] else b['widthloss']
def grow(cfg,size,r):
    top=[-99]; logtop=[-99]; spread=[0]; nblocks=[0]
    trunks=cfg['trunks']; bbd=[None]+cfg['branches']
    w0=size*cfg['sizemul']+cfg['sizevar'].next(1,r)
    t0=trunks[0]; dieAt=max(0,t0['dieat'].next(1,r)); twl=wl(t0,r)
    def gb(depth,dx,dy,dz,av,ah,cw,dieAt):
        if depth>30 or cw<=0: return
        br=bbd[min(depth,len(bbd)-1)]
        loss=twl if depth==0 else wl(br,r)
        curve=br['widthlosscurve']; sp=br['branchspacing'].next(1,r); bs=br['branchstart'].next(1,r)
        bq=br['branchquantity'].next(1,r); bwms=br['branchwidthmultiplier'].next(1,r)
        last=0; tot=cw/loss; it=0; inv=1/(cw/loss)
        while cw>0 and it<5000:
            it+=1
            cw-=loss
            if curve+cw/20<1: loss*=curve+cw/20
            seq=inv*(it-1)
            if cw<dieAt: break
            a=br['anglevertevolve'].next(av,seq); h=br['anglehorievolve'].next(ah,seq)
            s=math.sin(a); c=math.cos(h); sn=math.sin(h)
            ox=max(-.5,min(.5,.7*s*c)); oz=max(-.5,min(.5,.7*s*sn))
            g=br['gravitydrag']*math.sqrt(dx*dx+dz*dz)
            dx+=s*c/max(1,abs(g)); dy+=min(1,max(-1,math.cos(a)-g)); dz+=s*sn/max(1,abs(g))
            nblocks[0]+=1
            y=math.floor(dy); islog = cw>=0.3 and not br['nologs']
            top[0]=max(top[0],y + (1 if (cfg['willow'] and islog) else 0))
            if islog: logtop[0]=max(logtop[0],y)
            spread[0]=max(spread[0],abs(dx),abs(dz))
            d=math.sqrt(dx*dx+dy*dy+dz*dz)/tot
            if not d<bs and d>last+sp*(1-d):
                sp=br['branchspacing'].next(1,r); last=d
                q=br['branchquantityevolve'].next(bq,seq) if br['branchquantityevolve'].t is not None else br['branchquantity'].next(1,r)
                if r.random()<q%1.0: q+=1
                cw=here(int(q),br,depth+1,cw,bwms,seq,h,dx+ox,dy,dz+oz)
    def here(n,br,nd,cw,bwms,seq,ah,dx,dy,dz):
        prev=0; mind=min(math.pi/5,br['branchhorizontalangle'].var/5); first=True
        while n>0:
            n-=1
            cw*=br['branchwidthlossmul']
            a=ah+br['branchhorizontalangle'].next(1,r); k=10
            while not first and abs(a-prev)<mind and k>0:
                k-=1; a2=ah+br['branchhorizontalangle'].next(1,r)
                if abs(a-prev)<abs(a2-prev): a=a2
            if br['branchwidthmultiplierevolve'].t is not None: nw=cw*br['branchwidthmultiplierevolve'].next(bwms,seq)
            else: nw=br['branchwidthmultiplier'].next(cw,r)
            gb(nd,dx,dy,dz,br['branchverticalangle'].next(1,r),a,nw,max(0,br['dieat'].next(1,r)))
            first=False; prev=ah+a
        return cw
    for t in trunks:
        if r.random()<=t['probability']:
            bbd[0]=t
            gb(0,t['dx'],0,t['dz'],t['anglevert'].next(1,r),t['anglehori'].next(1,r),w0*t['widthmultiplier'],dieAt)
    # first block placed at dy=1 above ground block -> height in blocks = top + yOffset
    grow.blocks=nblocks[0]
    return top[0]+cfg['yoffset'], logtop[0]+cfg['yoffset'], 2*spread[0]+1

def main():
    TG=sys.argv[1]; PROPS=sys.argv[2]
    N=int(os.environ.get("N","600")); ONLY=os.environ.get("ONLY","").split(",") if os.environ.get("ONLY") else None
    props=lc(json5.load(open(PROPS)))
    r=random.Random(1)
    rows=[]
    for kind in ('treegens','shrubgens'):
      for v in props[kind]:
        g=v['generator']; p=os.path.join(TG,g+'.json')
        if not os.path.exists(p) or (ONLY and g not in ONLY): continue
        cfg=load(p)
        mn,mx,bon=v.get('minsize',0.2),v.get('maxsize',1.0),v.get('suitabilitysizebonus',0.5)
        hs=[];ls=[];ws=[]
        for i in range(N):
            size=mn+r.random()*(mx-mn)+bon*r.random()**2
            h,lt,w=grow(cfg,size,r); hs.append(h); ls.append(lt); ws.append(w)
        hmax=max(grow(cfg,mx+bon,r)[0] for _ in range(max(10,N//6)))
        hs.sort()
        rows.append((kind,g,mn,mx,bon,cfg['sizemul'],hs[len(hs)//2],hs[int(len(hs)*.9)],hmax,statistics.median(ws))); print('%s\t%s\tsize %.1f-%.1f+%.1f\tmul %.2f\tmedian %d\tp90 %d\tmax %d\tcrown %.0f'%rows[-1],flush=True)
    

if __name__=='__main__':
    main()

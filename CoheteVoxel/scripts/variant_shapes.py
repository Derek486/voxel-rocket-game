"""Distinct voxel silhouettes; free Python stdlib, editable dimensions in grid cells."""
import math

PROFILES = {
    'ligera': dict(radius=5, cabin=33, nose=39, tip=51, antenna=57, fin=11, fin_top=16, engine=1, center=2, pods=False),
    'actual': dict(radius=7, cabin=38, nose=44, tip=56, antenna=62, fin=13, fin_top=19, engine=2, center=3, pods=False),
    'expedicion': dict(radius=8, cabin=41, nose=48, tip=62, antenna=68, fin=15, fin_top=22, engine=2, center=4, pods=False),
    'robusta': dict(radius=10, cabin=43, nose=51, tip=69, antenna=76, fin=17, fin_top=24, engine=3, center=9, pods=True),
}

def build(cfg):
    kind=cfg['variant']; d={**PROFILES[kind], **cfg.get('shape',{})}
    r=d['radius']; cabin=d['cabin']; nose=d['nose']; tip=d['tip']
    cells={}; pivots={}; names=list(cfg['palette'])
    def put(x,y,z,owner,col,mat=0): cells[(x,y,z)]=(owner,names.index(col),mat)
    def section(x,y,radius):
        if kind=='ligera':
            return max(abs(x),abs(y)) <= math.floor(radius+.00001)
        if kind=='actual':
            rr=math.floor(radius+.00001)
            return max(abs(x),abs(y))<=rr and abs(x)+abs(y)<=max(rr,2*rr-2)
        return x*x+y*y <= (radius+.5)**2
    def column(cx,cy,z0,z1,radius,owner,col,mat=0):
        for z in range(z0,z1):
            for x in range(-math.ceil(radius),math.ceil(radius)+1):
                for y in range(-math.ceil(radius),math.ceil(radius)+1):
                    if section(x,y,radius): put(cx+x,cy+y,z,owner,col,mat)
    # A slimmer core for the scout, payload cylinder for expedition/heavy.
    for z in range(6,cabin):
        rr=r-1.5 if z<9 else r-.7 if z<12 else r
        col='graphite' if z<9 else 'shadow' if z in (12,cabin-3) else 'hull'
        if kind!='ligera' and z in (18,19): col='steel' if z==18 else 'shadow'
        column(0,0,z,z+1,rr,'01_Fuselage',col)
    pivots['01_Fuselage']=(.5,.5,6)
    # Small windows follow the circular outer surface, rather than jutting out.
    for z in range(cabin,nose):
        column(0,0,z,z+1,r if z<nose-1 else r-.3,'02_Cabin','hull')
        if cabin+1<=z<=cabin+3:
            for q in range(-2,3):
                for x,y,label in [(q,-r,'Front'),(q,r,'Rear'),(-r,q,'Left'),(r,q,'Right')]:
                    put(x,y,z,'03_Window_'+label,'cyan' if z==cabin+3 and q==-1 else 'glass',2)
    for z in range(nose,tip):
        t=(z-nose+1)/(tip-nose+1)
        # Heavy transport has a broader nose, scout a longer taper.
        exponent=.85 if kind=='ligera' else 1.12 if kind=='robusta' else 1
        if kind=='ligera':
            # Deliberate two-layer terraces and a square Minecraft-like footprint.
            rr=min(r,max(0,(tip-z-1)//2))
        elif kind=='actual':
            # A square body with cropped corners, broad paired steps on the nose.
            step=2*((z-nose)//2)
            rr=max(0,round((r-.3)*(1-step/(tip-nose-1))))
        else:
            rr=max(0,(r-.3)*math.cos(t*math.pi/2)**exponent)
        column(0,0,z,z+1,rr,'04_Nose','hull' if z<tip-2 else 'steel')
    pivots['04_Nose']=(.5,.5,nose)
    for z in range(tip,d['antenna']): put(0,0,z,'05_Antenna','graphite',1)
    put(0,0,d['antenna'],'05_Antenna','copper')
    # Four distinct propulsion assemblies. The heavy version has compact pods.
    c=d['center']; er=d['engine']
    for cx,cy,label in [(-c,-c,'FL'),(c,-c,'FR'),(-c,c,'RL'),(c,c,'RR')]:
        owner='10_Booster_'+label; pivots[owner]=(cx+.5,cy+.5,7)
        end=25 if d['pods'] else 6
        for z in range(4,end):
            rr=er if z<end-4 else max(0,er-(z-(end-4))*.8)
            column(cx,cy,z,z+1,rr,owner,'shadow' if z<8 else 'steel' if z==16 else 'hull',1 if z<8 else 0)
        if d['pods']:
            # Narrow diagonal struts: intersect both shells at two heights.
            for z in (10,18):
                for j in range(6,10):
                    sx=1 if cx>0 else -1; sy=1 if cy>0 else -1
                    for tx,ty in ((0,0),(sx,0),(0,sy)):
                        put(sx*j+tx,sy*j+ty,z,'06_Braces','graphite',1)
        for z in range(4):
            rr=er if z<2 else max(1,er-1)
            for x in range(-rr,rr+1):
                for y in range(-rr,rr+1):
                    if section(x,y,rr) and not section(x,y,0):
                        put(cx+x,cy+y,z,'11_Nozzle_'+label,'steel' if z==0 else 'graphite',1)
        column(cx,cy,3,4,0,'12_Core_'+label,'cyan',3)
    # Thin swept fins on the scout; deeper reinforced fins on transport.
    for dx,dy,label in [(1,0,'Right'),(-1,0,'Left'),(0,-1,'Front'),(0,1,'Rear')]:
        owner='20_Fin_'+label; pivots[owner]=(dx*(r-1)+.5,dy*(r-1)+.5,12)
        for z in range(3,d['fin_top']):
            reach=max(r,d['fin']-max(0,z-8)//2)
            inner=d['fin']-3 if z<6 else r-1
            for distance in range(inner,reach+1):
                for t in (range(-1,2) if kind=='robusta' else (0,)):
                    col='copper' if distance==reach and z in (5,6,7) else 'shadow'
                    put(dx*distance+(t if dy else 0),dy*distance+(t if dx else 0),z,owner,col)
        for z in range(11,14):
            for t in (-1,1): put(dx*r+(t if dy else 0),dy*r+(t if dx else 0),z,'21_Hinge_'+label,'graphite',1)
    # Embedded service panel and a small unique ID stripe.
    for x in range(-2,3):
        for z in range(20,25): put(x,-r,z,'30_ServicePanel','shadow')
    for z in (21,23):
        for x in range(-1,2): put(x,-r,z,'31_Vents','graphite',1)
    put(2,-r,24,'32_Latch','copper')
    for z in range(29,min(cabin-2,34)): put(0,-r,z,'01_Fuselage','marking')
    for x in range(-1,2): put(x,-r,28,'01_Fuselage','copper')
    for z in range(15,cabin-6):
        if not cells.get((0,r,z),('',))[0].startswith(('20_Fin_','21_Hinge_')):
            put(0,r,z,'33_RearSpine','graphite',1)
    for z in (16,24):
        if not cells.get((0,r,z),('',))[0].startswith(('20_Fin_','21_Hinge_')):
            put(0,r,z,'34_RearClips','steel',1)
    if kind!='ligera':
        # Payload fairing seams across the cylinder, kept visually restrained.
        for z in (26,36):
            if z<cabin:
                for x in range(-2,3): put(x,-r,z,'01_Fuselage','shadow')
    if kind=='robusta':
        # Four narrow armored chines give the large hull a stronger silhouette.
        for dx,dy in [(1,0),(-1,0),(0,1),(0,-1)]:
            for z in range(13,37):
                for q in range(-1,2):
                    put(dx*(r+1)+(q if dy else 0),dy*(r+1)+(q if dx else 0),z,'35_ArmorRails','shadow' if z not in (15,33) else 'steel',1)
    return cells,pivots

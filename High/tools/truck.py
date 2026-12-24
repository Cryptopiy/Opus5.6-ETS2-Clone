# Blender: three original cabover tractors, chassis and wheels. Coordinates below are Godot local (x right, y up, z back)
import bpy,bmesh,math,sys,os,numpy as np
from mathutils import Vector,Matrix,Euler
OUT=sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
B=lambda x,y,z:Vector((x,-z,y))
MATS={}
def mat(n):
    if n not in MATS:
        m=bpy.data.materials.new(n); m.use_nodes=True; MATS[n]=m
    return MATS[n]
parts=[]
def add(me,n,mods=(),smooth=35):
    me.materials.append(mat(n)); o=bpy.data.objects.new(n,me); bpy.context.scene.collection.objects.link(o)
    for f in me.polygons:f.use_smooth=True
    for t,k in mods:
        d=o.modifiers.new(t,t)
        for a,v in k.items():setattr(d,a,v)
    parts.append(o); o['smooth']=smooth; return o
BEND=[0.,1.24]
def wrap(p):  # plan curvature of the nose
    x,y,z=p; c,h=BEND; t=min(1.,abs(x)/h); return (x,y,z+c*t*t+(c*1.6*max(0,t-.72)**2*4))
def mesh(vs,fs,n,mods=(),smooth=35,bend=False,out=None):
    me=bpy.data.meshes.new(n); me.from_pydata([B(*(wrap(v) if bend else v)) for v in vs],[],fs); bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.normal_update()
    if out and len(bm.verts)==sum(len(f.verts) for f in bm.faces):
        bmesh.ops.reverse_faces(bm,faces=[f for f in bm.faces if f.normal.dot(B(*out))<0])
    elif out and sum((f.normal*f.calc_area() for f in bm.faces),Vector()).dot(B(*out))<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    bm.to_mesh(me); me.update(); return add(me,n,mods,smooth)
def box(n,c,s,b=.012,r=(0,0,0),seg=3,bend=False,nx=1,taper=0.):
    R=Euler(r).to_matrix(); vs=[];fs=[]
    for i in range(nx+1):
        u=i/nx-.5
        for y,z in [(-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)]:
            v=R@Vector((u*s[0]*(1-taper*(y+.5)),y*s[1],z*s[2])); vs.append((v.x+c[0],v.y+c[1],v.z+c[2]))
        if i: k=i*4-4; fs+=[(k+j,k+(j+1)%4,k+4+(j+1)%4,k+4+j) for j in range(4)]
    fs+=[(0,1,2,3),tuple(nx*4+j for j in (3,2,1,0))]
    m=[('BEVEL',dict(width=min(b,min(s)*.49),segments=seg,limit_method='ANGLE',angle_limit=.6,harden_normals=False))] if b>0 else []
    return mesh(vs,fs,n,m,bend=bend)
def prism(n,poly,z0,z1,b=.01,bend=False,axis='z',seg=3,cx=0.):
    k=len(poly); f=(lambda a,c,d:(a,c,d)) if axis=='z' else (lambda a,c,d:(d,c,a))
    vs=[f(p[0],p[1],z0) for p in poly]+[f(p[0],p[1],z1) for p in poly]
    fs=[tuple(range(k)),tuple(range(2*k-1,k-1,-1))]+[(i,(i+1)%k,k+(i+1)%k,k+i) for i in range(k)]
    return mesh(vs,fs,n,[('BEVEL',dict(width=b,segments=seg,limit_method='ANGLE',angle_limit=.5))] if b else [],bend=bend)
def cyl(n,a,b,r,r2=None,seg=20,cap=True):
    a,b=Vector(a),Vector(b); d=(b-a).normalized(); u=d.orthogonal().normalized(); w=d.cross(u); r2=r if r2 is None else r2
    vs=[tuple(a+(u*math.cos(t)+w*math.sin(t))*r) for t in np.linspace(0,2*math.pi,seg,False)]+[tuple(b+(u*math.cos(t)+w*math.sin(t))*r2) for t in np.linspace(0,2*math.pi,seg,False)]
    fs=[(i,(i+1)%seg,seg+(i+1)%seg,seg+i) for i in range(seg)]
    if cap:fs+=[tuple(range(seg)),tuple(range(2*seg-1,seg-1,-1))]
    return mesh(vs,fs,n)
def tube(n,pts,r,seg=10):
    c=bpy.data.curves.new(n,'CURVE'); c.dimensions='3D'; c.bevel_depth=r; c.bevel_resolution=max(1,seg//4); c.use_fill_caps=True; s=c.splines.new('BEZIER' if len(pts)>2 else 'POLY')
    if len(pts)>2:
        s.bezier_points.add(len(pts)-1)
        for q,p in zip(s.bezier_points,pts): q.co=B(*p); q.handle_left_type=q.handle_right_type='AUTO'
        c.resolution_u=5
    else:
        s.points.add(1)
        for q,p in zip(s.points,pts): q.co=(*B(*p),1)
    o=bpy.data.objects.new(n,c); bpy.context.scene.collection.objects.link(o); dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); bpy.data.objects.remove(o); me.materials.clear(); return add(me,n)
def lathe(n,prof,c,axis=(1,0,0),seg=48,sm=35):
    ax=Vector(axis).normalized(); u=ax.orthogonal().normalized(); w=ax.cross(u); C=Vector(c); vs=[];k=len(prof)
    for t in np.linspace(0,2*math.pi,seg,False):
        for a,r in prof: vs.append(tuple(C+ax*a+(u*math.cos(t)+w*math.sin(t))*r))
    fs=[(i*k+j,i*k+j+1,((i+1)%seg)*k+j+1,((i+1)%seg)*k+j) for i in range(seg) for j in range(k-1)]
    return mesh(vs,fs,n,smooth=sm)
def both(f):
    for s in (-1,1): f(s)
def finish(name):
    dg=bpy.context.evaluated_depsgraph_get(); by={}
    for o in parts:
        me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); q=bpy.data.objects.new('x',me); bpy.context.scene.collection.objects.link(q)
        me.set_sharp_from_angle(angle=math.radians(o['smooth'])) 
        for l in list(me.uv_layers):
            pass
        by.setdefault(o.name.split('.')[0],[]).append(q)
    for o in parts: bpy.data.objects.remove(o)
    parts.clear(); objs=[]
    for n,l in by.items(): objs+=l
    # keep uv layers consistent before joining
    for o in objs:
        me=o.data
        while len(me.uv_layers)<2: me.uv_layers.new(name=['UVMap','side'][len(me.uv_layers)])
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]; bpy.ops.object.join(); o=bpy.context.view_layer.objects.active; o.name=name
    bpy.ops.export_scene.gltf(filepath=f'{OUT}/{name}.glb',use_selection=True,export_materials='EXPORT',export_apply=True,export_normals=True,export_texcoords=True)
    print('##',name,len(o.data.polygons),[m.name for m in o.data.materials]); bpy.data.objects.remove(o)
# ---------------------------------------------------------------- shells
def interp(t,k):
    a=np.array(k,float); return float(np.interp(t,a[:,0],a[:,1]))
def smooth_interp(t,k):
    from itertools import pairwise
    a=np.array(k,float); d=np.gradient(a[:,1],a[:,0]); i=int(np.clip(np.searchsorted(a[:,0],t)-1,0,len(a)-2)); h=a[i+1,0]-a[i,0]; u=(t-a[i,0])/h
    s0=(a[i+1,1]-a[i,1])/h; d0,d1=[(0 if (x*s0<=0) else math.copysign(min(abs(x),3*abs(s0)),s0)) for x in (d[i],d[i+1])]
    return (2*u**3-3*u*u+1)*a[i,1]+(u**3-2*u*u+u)*h*d0+(-2*u**3+3*u*u)*a[i+1,1]+(u**3-u*u)*h*d1
def shell(T):
    """front/side skin swept over height. uv = (x or z, y); second uv: 1 on the nose, 0 on the flanks"""
    top=T['top']; ys=sorted(set(np.round(np.concatenate([np.linspace(T['y0'],3.0,26),3.0+(top-3.0)*np.sin(np.linspace(0,math.pi/2,26))]),4)))
    for part in ('flank','nose'):
        vs=[];uv=[];rows=[]
        for y in ys:
            xh=smooth_interp(y,T['half']); zf=smooth_interp(y,T['front']); c=T['crown']; rc=T['corner']; row=[]
            f=lambda x:zf+c*(x/1.24)**2+rc*(1-math.sqrt(max(0,1-(max(0,abs(x)-(xh-rc))/rc)**2)))
            a45=math.radians(50)
            if part=='nose':
                xs=list(np.linspace(0,xh-rc,9))+[xh-rc+rc*math.sin(t) for t in np.linspace(0,a45,7)[1:]]
                xs=[-x for x in xs[::-1]][:-1]+xs; row=[(x,y,f(x),x) for x in xs]
                rows.append(row)
            else:
                xs=[xh-rc+rc*math.sin(t) for t in np.linspace(a45,math.pi/2,7)]; z1=f(xs[-1]); zr=smooth_interp(y,T['rear'])
                row=[(x,y,f(x),f(x)) for x in xs]+[(xh+(-.012 if j==14 else 0),y,z1+(zr-z1)*j/14,z1+(zr-z1)*j/14) for j in range(1,15)]+[(xh-.05,y,zr+.03,zr+.03),(0,y,zr+.03,zr+.03)]
                rows.append(row)
        for sgn in ((1,) if part=='nose' else (1,-1)):
            n=len(rows[0]); vs=[(p[0]*sgn,p[1],p[2]) for r in rows for p in r]; uv=[(p[3],p[1]) for r in rows for p in r]
            fs=[(i*n+j,i*n+j+1,(i+1)*n+j+1,(i+1)*n+j) for i in range(len(rows)-1) for j in range(n-1)]
            me=bpy.data.meshes.new('paint'); me.from_pydata([B(*v) for v in vs],[],fs)
            u0=me.uv_layers.new(name='UVMap'); u1=me.uv_layers.new(name='side')
            for l in me.loops: u0.data[l.index].uv=uv[l.vertex_index]; u1.data[l.index].uv=(1. if part=='nose' else 0.,0.)
            bm=bmesh.new(); bm.from_mesh(me); 
            c=sum((f.calc_center_median() for f in bm.faces),Vector())/len(bm.faces); 
            f0=max(bm.faces,key=lambda f:abs((f.calc_center_median()-B(0,2,0)).x) if part!='nose' else -(f.calc_center_median()-B(0,1.8,-2)).length)
            out=(f0.calc_center_median()-B(0,2,0)).normalized() if part!='nose' else B(0,0,-1)
            if f0.normal.dot(out)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
            bm.to_mesh(me); 
            skin=add(me,'paint',smooth=60)
            # glazing: same skin 14 mm inside, only the window band
            gl=me.copy(); gl.materials.clear(); bm=bmesh.new(); bm.from_mesh(gl); bm.normal_update()
            off={v:v.co-v.normal*.014 for v in bm.verts}
            for v,p in off.items(): v.co=p
            lo,hi=T['glass']; kill=[f for f in bm.faces if not(lo-.12<f.calc_center_median().z<hi+.12) or (part!='nose' and -f.calc_center_median().y>.62)]
            bmesh.ops.delete(bm,geom=kill,context='FACES'); bm.to_mesh(gl); add(gl,'pane',smooth=60)
    ys_=top; # roof cap
    r=rows[-1] if False else None
def common(T):
    top=T['top']; zf=lambda y:smooth_interp(y,T['front']); BEND[0]=T['crown']
    # floor pan, back wall insert, wheel arch
    box('dark',(0,1.16,-.1),(2.3,.22,2.1),.03)
    def side(s):
        # fender: arch around the wheel
        seg=[(.70*math.cos(a),.54+.70*math.sin(a)) for a in np.linspace(math.radians(8),math.radians(172),25)]; y1=T['y0']+.03
        poly=[(.78,.60),(.78,y1),(-1.28,y1),(-1.28,.62),(-.78,.62)]+[(-x,y) for x,y in seg][0:0]
        poly=[(.80,y1),(.80,.66),(.70,.62)]+seg+[(-.70,.60),(-.72,T['sill']),(-1.24,T['sill']),(-1.26,y1)]
        prism('paint2',poly,s*1.235,s*.86,.018,axis='x')
        seg2=[(.655*math.cos(a),.54+.655*math.sin(a)) for a in np.linspace(math.radians(4),math.radians(176),25)]; seg3=[(.70*math.cos(a),.54+.70*math.sin(a)) for a in np.linspace(math.radians(176),math.radians(4),25)]
        prism('dark',seg2+seg3,s*1.262,s*.84,.012,axis='x')
        # steps
        for i,y in enumerate(T['steps']):
            box('dark',(s*1.13,y,-.98),(.24,.05,.44),.014); box('chrome',(s*1.15,y+.028,-.98),(.17,.006,.38),.002)
            for k in range(5): box('dark',(s*1.15,y+.033,-1.13+k*.075),(.16,.006,.012),0)
        box('dark',(s*1.06,(T['sill']+T['y0'])*.5,-.98),(.1,T['y0']-T['sill'],.46),.01)
        # mirrors: two arms, twin housings, painted caps
        zz=-1.16; x0=1.2; X=1.46
        tube('dark',[(s*x0,3.12,zz+.16),(s*(X-.06),3.16,zz),(s*X,3.0,zz)],.022); tube('dark',[(s*x0,2.02,zz+.12),(s*(X-.06),2.0,zz),(s*X,2.14,zz)],.022)
        prism('dark',[(s*(X-.13),2.36),(s*(X-.15),2.92),(s*(X-.09),3.02),(s*(X+.10),3.02),(s*(X+.15),2.9),(s*(X+.14),2.36)],zz-.10,zz+.07,.035)
        prism('paint2' if T['caps'] else 'dark',[(s*(X-.11),2.42),(s*(X-.125),2.9),(s*(X-.07),2.99),(s*(X+.08),2.99),(s*(X+.125),2.88),(s*(X+.115),2.42)],zz-.135,zz-.06,.035)
        prism('dark',[(s*(X-.12),2.08),(s*(X-.13),2.31),(s*(X+.13),2.31),(s*(X+.12),2.08)],zz-.09,zz+.07,.035)
        box('mirror',(s*X,2.69,zz+.072),(.23,.56,.006),.002); box('mirror',(s*X,2.195,zz+.072),(.21,.18,.006),.002)
        box('amber',(s*(X+.02),2.36,zz-.128),(.1,.022,.02),.005)
        # door handle, grab rails, marker, hinges
        box('dark',(s*1.249,1.80,.30),(.03,.055,.21),.012); box('black',(s*1.242,1.815,.30),(.02,.085,.16),.01)
        tube('chrome',[(s*1.262,1.42,.60),(s*1.29,1.5,.60),(s*1.29,2.75,.60),(s*1.262,2.83,.60)],.016)
        box('amber',(s*1.25,1.32,.52),(.014,.05,.1),.004)
        # side deflector behind the cab
        zr=smooth_interp(2.2,T['rear']); f=[(zr+.02,1.2),(zr+.02,min(top-.22,3.75)),(zr+.30,min(top-.34,3.6)),(zr+.42,1.2)]
        prism('paint2',f,s*1.235,s*1.20,.012,axis='x'); box('dark',(s*1.214,2.3,zr+.42),(.03,2.1,.05),.01)
        # wipers
        w=zf(2.1)
        tube('dark',[(s*.52-.35,2.055,w-.035),(s*.52+.02,2.10,w-.05),(s*.52+.38,2.17,w-.045)],.009); box('black',(s*.52+.2,2.185,w-.028),(.62,.012,.016),.003,r=(0,0,.10),bend=False)
    both(side)
    # rear wall equipment
    zr=smooth_interp(2.2,T['rear'])
    box('dark',(.62,2.3,zr+.12),(.52,2.2,.24),.05); box('dark',(.62,3.35,zr+.12),(.44,.3,.2),.04)
    for k in range(9): box('black',(.62,3.25+k*.025,zr+.225),(.38,.008,.02),0)
    cyl('steel',(-.75,1.25,zr+.13),(-.75,2.9,zr+.13),.07); 
    box('paint2',(0,1.24,zr+.02),(2.3,.2,.06),.01)
    # number plate, tow eyes, horns
    box('plate',(0,T['plate'],T['pz']),(.52,.11,.014),.003,bend=True)
    both(lambda s:cyl('dark',(s*.62,T['plate'],T['pz']+.02),(s*.62,T['plate'],T['pz']-.012),.045))
def lamp(T,s,poly,z,projs,drl):
    k=[(s*a,b) for a,b in poly]; prism('black',k,z-.012,z+.14,.012,bend=True)
    cx=sum(p[0] for p in poly)/len(poly); cy=sum(p[1] for p in poly)/len(poly)
    prism('chromedark',[(s*(cx+(a-cx)*.93),cy+(b-cy)*.9) for a,b in poly],z-.018,z+.05,.006,bend=True)
    for (x,y,r) in projs:
        X,Y,Z=wrap((s*x,y,z)); lathe('chrome',[(.03,r*.45),(-.006,r*.8),(-.022,r),(-.026,r*1.08),(-.018,r*1.14)],(X,Y,Z),(0,0,1),28); lathe('lens',[(-.03,.0001),(-.028,r*.3),(-.016,r*.62),(0,r*.78)],(X,Y,Z),(0,0,1),24); 
    for a,b in zip(drl[:-1],drl[1:]):
        A=wrap((s*a[0],a[1],z-.026)); C=wrap((s*b[0],b[1],z-.026)); tube('drl',[A,C],.0085,8)
    prism('cover',[(s*(cx+(a-cx)*.985),cy+(b-cy)*.97) for a,b in poly],z-.047,z-.04,.004,bend=True)
def vard():
    T=dict(y0=1.22,top=3.96,half=[(1.2,1.238),(1.9,1.245),(2.3,1.24),(3.1,1.205),(3.5,1.16),(3.8,1.06),(3.96,.86)],front=[(1.2,-1.45),(1.95,-1.455),(2.15,-1.44),(3.08,-1.235),(3.3,-1.13),(3.62,-.93),(3.86,-.62),(3.96,-.2)],rear=[(1.2,.80),(3.6,.80),(3.85,.72),(3.96,.45)],crown=.085,corner=.23,glass=(2.05,3.12),steps=[.42,.74],sill=.36,caps=True,plate=.50,pz=-1.545)
    shell(T); common(T); z=-1.455
    prism('black',[(-.86,.86),(-.93,1.92),(.93,1.92),(.86,.86)],z-.035,z+.05,.03,bend=True)
    for i in range(6):
        y=1.0+i*.158; w=.79+.022*i; box('chrome',(0,y+.05,z-.062),(2*w,.036,.05),.012,bend=True,nx=14); box('chromedark',(0,y+.012,z-.048),(2*w,.052,.03),.01,r=(.5,0,0),bend=True,nx=14)
    for i in range(24): box('black',((i-11.5)*.068,1.36,z-.032),(.006,.95,.02),0,bend=True)
    prism('chromeline',[(-.90,.84),(-.965,1.95),(.965,1.95),(.90,.84),(.875,.84),(.935,1.925),(-.935,1.925),(-.875,.84)],z-.045,z,.006,bend=True)
    # bumper
    prism('paint2',[(-1.2,.36),(-1.235,.62),(-1.22,1.0),(-.92,1.0),(-.88,.82),(.88,.82),(.92,1.0),(1.22,1.0),(1.235,.62),(1.2,.36),(.9,.30),(-.9,.30)],z-.055,z+.42,.035,bend=True)
    prism('black',[(-.72,.60),(-.76,.76),(.76,.76),(.72,.60)],z-.068,z,.012,bend=True)
    for i in range(3): box('dark',(0,.63+i*.045,z-.072),(1.38,.012,.03),.004,bend=True,nx=10)
    box('dark',(0,.33,z-.03),(1.9,.07,.12),.02,bend=True,nx=12)
    both(lambda s:lamp(T,s,[(.80,.90),(.83,1.07),(1.0,1.2),(1.235,1.25),(1.245,.93),(1.18,.86)],z-.02,[(.92,.99,.058),(1.06,1.03,.058)],[(.86,1.10),(1.0,1.18),(1.2,1.215),(1.21,.95)]))
    both(lambda s:(box('black',(s*.98,.60,z-.05),(.32,.13,.04),.02,bend=True,nx=4),box('fog',(s*.93,.60,z-.072),(.1,.06,.012),.012,bend=True),box('amberlamp',(s*1.08,.60,z-.072),(.1,.06,.012),.012,bend=True)))
    # visor and roof lamps
    vz=smooth_interp(3.2,T['front']); prism('smoke',[(-1.15,3.10),(-1.12,3.30),(1.12,3.30),(1.15,3.10)],vz-.17,vz-.135,.012,bend=True); both(lambda s:tube('dark',[(s*.9,3.27,vz-.13),(s*.9,3.29,vz+.02)],.014))
    both(lambda s:(prism('black',[(s*.66,3.50),(s*.70,3.60),(s*1.0,3.56),(s*1.02,3.48)],smooth_interp(3.55,T['front'])-.03,smooth_interp(3.55,T['front'])+.12,.014,bend=True),box('drl',(s*.85,3.535,smooth_interp(3.55,T['front'])-.028),(.24,.03,.014),.006,bend=True)))
    both(lambda s:box('chrome',(s*1.249,1.52,-.25),(.01,.02,1.0),.003)); finish('vard'); return T
def hamn():
    T=dict(y0=1.24,top=3.42,half=[(1.2,1.235),(2.1,1.24),(3.0,1.215),(3.25,1.17),(3.37,1.06),(3.42,.9)],front=[(1.2,-1.43),(2.05,-1.43),(2.2,-1.415),(3.0,-1.285),(3.15,-1.235),(3.3,-1.08),(3.39,-.8),(3.42,-.3)],rear=[(1.2,.62),(3.1,.62),(3.35,.55),(3.42,.3)],crown=.06,corner=.14,glass=(2.07,3.05),steps=[.44,.78],sill=.38,caps=False,plate=.46,pz=-1.60)
    shell(T); common(T); z=-1.43
    # wide ribbed mask over two thirds of the face
    prism('paint2',[(-1.07,1.17),(-1.07,2.0),(1.07,2.0),(1.07,1.17)],z-.035,z+.04,.02,bend=True)
    for i in range(5):
        y=1.27+i*.148; box('black',(0,y,z-.040),(2.0,.085,.02),.006,bend=True,nx=14); box('chrome',(0,y+.052,z-.050),(2.04,.020,.026),.006,bend=True,nx=14)
        for k in range(4): box('dark',(0,y-.028+k*.019,z-.05),(1.96,.004,.01),0,bend=True)
    # heavy square plastic bumper with step
    prism('dark',[(-1.24,.34),(-1.25,1.12),(1.25,1.12),(1.24,.34),(1.0,.28),(-1.0,.28)],z-.12,z+.40,.03,bend=True)
    prism('black',[(-.62,.62),(-.62,1.0),(.62,1.0),(.62,.62)],z-.13,z-.05,.014,bend=True)
    for i in range(6): box('dark',(0,.655+i*.06,z-.135),(1.2,.016,.03),.005,bend=True,nx=8)
    box('chromedark',(0,1.125,z-.07),(1.5,.012,.13),.004,bend=True,nx=10)
    both(lambda s:lamp(T,s,[(.70,.74),(.70,1.02),(1.2,1.02),(1.2,.74)],z-.12,[(.83,.88,.085),(1.03,.88,.075)],[(.75,.775),(1.12,.775)]))
    both(lambda s:(box('amberlamp',(s*1.16,.88,z-.155),(.06,.22,.02),.01,bend=True),box('black',(s*.94,.54,z-.125),(.5,.15,.03),.02,bend=True,nx=4),lathe('chrome',[(.02,.02),(0,.05),(-.02,.056)],wrap((s*.84,.54,z-.13)),(0,0,1),20),lathe('fog',[(-.012,.0001),(0,.048)],wrap((s*.84,.54,z-.14)),(0,0,1),20)))
    both(lambda s:[box('dark',(s*1.245,1.34+k*.05,-.24),(.014,.018,1.12),.004) for k in range(3)])
    # short steel visor, air horns, ribbed sleeper side
    vz=smooth_interp(3.06,T['front']); prism('paint2',[(-1.12,3.06),(-1.10,3.17),(1.10,3.17),(1.12,3.06)],vz-.15,vz-.13,.006,bend=True); both(lambda s:tube('dark',[(s*.95,3.15,vz-.13),(s*.95,3.17,vz+.04)],.012))
    for x in (-.42,-.28): lathe('chrome',[(0,.001),(.0,.05),(.04,.036),(.12,.022),(.42,.018),(.5,.03)],(x,3.52,-.85),(0,0,1),20); box('dark',(x,3.46,-.55),(.03,.08,.05),.005)
    both(lambda s:[box('paint2',(s*1.235,1.55+k*.17,.38),(.03,.06,.30),.012) for k in range(9)])
    finish('hamn'); return T
def lyng():
    T=dict(y0=1.18,top=4.02,half=[(1.18,1.235),(1.9,1.245),(2.3,1.238),(3.05,1.19),(3.45,1.13),(3.8,1.0),(3.96,.84),(4.02,.68)],front=[(1.18,-1.47),(1.7,-1.485),(2.1,-1.46),(3.02,-1.20),(3.3,-1.02),(3.65,-.68),(3.9,-.28),(4.02,.15)],rear=[(1.18,.86),(3.7,.86),(3.92,.80),(4.02,.62)],crown=.13,corner=.32,glass=(2.02,3.1),steps=[.40,.72],sill=.34,caps=True,plate=.47,pz=-1.575)
    shell(T); common(T); z=-1.485
    # black mask: long shield tapering to the bumper
    prism('black',[(-.70,.72),(-.98,1.30),(-1.02,1.99),(1.02,1.99),(.98,1.30),(.70,.72)],z-.032,z+.06,.04,bend=True)
    for i in range(4):
        y=.86+i*.15; w=.66+i*.075; box('chrome',(0,y+.055,z-.056),(2*w,.018,.045),.007,bend=True,nx=14); box('dark',(0,y,z-.045),(2*w,.075,.03),.02,bend=True,nx=14)
        for k in range(18): box('black',((k-8.5)*w*.108,y,z-.062),(.012,.055,.012),.003,bend=True)
    box('chrome',(0,1.62,z-.040),(.34,.05,.012),.005,bend=True,nx=4)
    prism('paint2',[(-1.18,.34),(-1.24,.60),(-1.235,1.18),(-1.0,1.18),(-.72,.68),(.72,.68),(1.0,1.18),(1.235,1.18),(1.24,.60),(1.18,.34),(.8,.27),(-.8,.27)],z-.05,z+.44,.045,bend=True)
    prism('black',[(-.60,.40),(-.66,.60),(.66,.60),(.60,.40)],z-.062,z,.02,bend=True)
    for i in range(3): box('dark',(0,.44+i*.055,z-.068),(1.14,.014,.03),.004,bend=True,nx=10)
    # vertical headlamps
    both(lambda s:lamp(T,s,[(.90,.80),(1.03,1.16),(1.10,1.42),(1.235,1.46),(1.24,.80),(1.14,.70)],z-.018,[(1.10,1.24,.05),(1.10,1.08,.054),(1.08,.91,.054)],[(1.0,.98),(1.055,1.2),(1.12,1.40),(1.21,1.43),(1.215,.84),(1.13,.74)]))
    both(lambda s:(prism('black',[(s*.84,.44),(s*.90,.58),(s*1.16,.60),(s*1.17,.46)],z-.062,z,.018,bend=True),box('fog',(s*1.0,.52,z-.07),(.16,.03,.012),.01,bend=True,nx=2)))
    vz=smooth_interp(3.15,T['front']); prism('smoke',[(-1.10,3.02),(-1.05,3.22),(1.05,3.22),(1.10,3.02)],vz-.15,vz-.12,.012,bend=True)
    both(lambda s:(prism('black',[(s*.50,3.62),(s*.58,3.72),(s*.92,3.60),(s*.97,3.48)],smooth_interp(3.6,T['front'])-.03,smooth_interp(3.6,T['front'])+.2,.018,bend=True),tube('drl',[wrap((s*.56,3.655,smooth_interp(3.6,T['front'])-.03)),wrap((s*.90,3.535,smooth_interp(3.6,T['front'])-.03))],.011)))
    both(lambda s:(tube('dark',[(s*.9,3.86,.2),(s*.95,4.28,.42)],.006),prism('dark',[(.10,.36),(.10,1.02),(2.5,1.02),(2.5,.36)][:0] or [(1.0,.40),(1.0,1.10),(1.12,1.10),(1.12,.40)],s*1.2,s*1.0,.01,axis='x')))
    finish('lyng'); return T
def chassis():
    def side(s):
        box('chassis',(s*.42,.93,2.1),(.085,.30,5.6),.012); box('chassis',(s*.46,1.075,2.1),(.09,.012,5.6),0); box('chassis',(s*.46,.785,2.1),(.09,.012,5.6),0)
        for k in range(16): cyl('steel',(s*.462,.93+(.07 if k%2 else -.07),1.0+k*.24),(s*.478,.93+(.07 if k%2 else -.07),1.0+k*.24),.014,seg=6)
        # rear mudguards as arcs
        a0,a1=math.radians(20),math.radians(160); n=18; vs=[];R=.60
        for t in np.linspace(a0,a1,n):
            for x in (.70,1.235): vs.append((s*x,.52+R*math.sin(t),3.64+R*math.cos(t)))
        for t in np.linspace(a0,a1,n):
            for x in (.70,1.235): vs.append((s*x,.52+(R-.018)*math.sin(t),3.64+(R-.018)*math.cos(t)))
        fs=[(2*i,2*i+1,2*i+3,2*i+2) for i in range(n-1)]+[(2*n+2*i,2*n+2*i+2,2*n+2*i+3,2*n+2*i+1) for i in range(n-1)]+[(2*i+1,2*n+2*i+1,2*n+2*i+3,2*i+3) for i in range(n-1)]+[(2*i,2*i+2,2*n+2*i+2,2*n+2*i) for i in range(n-1)]
        mesh(vs,fs,'dark',smooth=40); box('dark',(s*.97,.44,4.245),(.52,.42,.012),.004); box('stop',(s*.98,.80,4.38),(.40,.14,.05),.012); box('amberlamp',(s*1.12,.80,4.40),(.10,.11,.035),.008)
        # wheel hub reduction, springs, air bellows, shocks
        cyl('chassis',(s*.55,.52,0),(s*.9,.52,0),.11); lathe('rubber',[(-.13,.09),(-.10,.125),(-.05,.105),(0,.128),(.05,.105),(.10,.125),(.13,.09)],(s*.44,.63,3.25),(0,1,0),24); lathe('rubber',[(-.13,.09),(-.10,.125),(-.05,.105),(0,.128),(.05,.105),(.10,.125),(.13,.09)],(s*.44,.63,4.05),(0,1,0),24)
        cyl('dark',(s*.62,.45,3.95),(s*.55,.98,4.12),.035); box('chassis',(s*.52,.60,0),(.08,.05,1.5),.01); box('chassis',(s*.52,.565,0),(.08,.03,1.1),.01)
    both(side)
    # aluminium tank left, SCR box and air tanks right
    prism('alu',[(-1.20,.42),(-1.20,1.02),(-.60,1.02),(-.60,.42)],1.02,2.42,.10,seg=6)
    for z in (1.28,2.14): prism('dark',[(-1.212,.408),(-1.212,1.032),(-.588,1.032),(-.588,.408)],z-.035,z+.035,.10,seg=5)
    for z in (1.15,1.6,2.02): box('alu',(-1.203,.72,z),(.008,.4,.02),.003)
    cyl('black',(-1.0,1.0,1.75),(-1.0,1.07,1.75),.055); 
    prism('dark',[(1.20,.44),(1.20,1.0),(.60,1.0),(.60,.44)],1.02,1.72,.04); 
    for k in range(7): box('black',(1.203,.53+k*.062,1.37),(.008,.03,.5),.003)
    for z in (1.86,2.14): lathe('alu',[(-.56,.0001),(-.555,.07),(-.52,.125),(-.48,.14),(-.02,.14),(.02,.125),(.05,.07),(.056,.0001)],(1.12,.66,z),(1,0,0),28)
    cyl('steel',(1.0,1.0,2.45),(1.0,1.0,2.75),.075); cyl('steel',(1.0,1.0,2.75),(1.18,.95,2.98),.07)
    box('checker',(0,1.10,1.62),(1.5,.025,1.0),.004)
    for z in (.4,1.5,2.7,4.6): box('chassis',(0,.92,z),(.8,.2,.12),.01)
    cyl('chassis',(0,.52,-.0),(0,.52,.001),.01); cyl('chassis',(-.82,.52,3.64),(.82,.52,3.64),.10); lathe('chassis',[(-.24,.08),(-.18,.19),(-.08,.245),(.08,.245),(.18,.19),(.24,.08)],(0,.54,3.64),(1,0,0),28); cyl('steel',(0,.72,1.2),(0,.60,3.4),.055); box('chassis',(0,.50,0),(1.7,.09,.11),.02)
    box('dark',(0,.86,.0),(.72,.62,1.35),.06)
    # fifth wheel
    vs=[(.46*math.cos(a),1.19,3.32+.44*math.sin(a)) for a in np.linspace(math.radians(118),math.radians(422),30)]; k=len(vs); vs2=[(x,1.155,z) for x,y,z in vs]
    mesh(vs+vs2,[tuple(range(k)),tuple(range(2*k-1,k-1,-1))]+[(i,(i+1)%k,k+(i+1)%k,k+i) for i in range(k)],'grease',[('BEVEL',dict(width=.006,segments=2,limit_method='ANGLE'))])
    both(lambda s:box('chassis',(s*.36,1.09,3.32),(.1,.14,.34),.02))
    # suzi coils
    for i,n in enumerate(['redline','blueline','dark']):
        pts=[(-.36+i*.24+.05*math.sin(j*.9),1.62-.22*math.sin(j*math.pi/110)+.05*math.cos(j*.9),.98+j*.0105) for j in range(111)]; tube(n,pts[::1],.0085,6)
    finish('chassis')
def wheel(name,drive):
    # axis x, outside towards +x, centre at origin
    R=.519; w=.158
    lathe('rubber',[(-w*.86,.30),(-w*.98,.33),(-w*1.06,.40),(-w*1.03,.46),(-w*.90,.497),(-w*.80,R-.006),(w*.80,R-.006),(w*.90,.497),(w*1.03,.46),(w*1.06,.40),(w*.98,.33),(w*.86,.30)],(0,0,0),seg=96,sm=28)
    # circumferential ribs with sipes, shoulder blocks
    N=60 if not drive else 44
    for row,(a,b) in enumerate([(-.80,-.52),(-.46,-.18),(-.12,.12),(.18,.46),(.52,.80)]):
        for i in range(N):
            t0=2*math.pi*(i+(.5 if row%2 else 0))/N; t1=t0+2*math.pi/N*(.90 if not drive else .74); vs=[]
            for t in (t0,(t0+t1)/2,t1):
                sh=.012*math.sin((row+1)*1.7)*(1 if t!=t0 else 0)
                for x,r in ((a*w,R-.012),(a*w,R+.004),(b*w,R+.004),(b*w,R-.012)): vs.append((x+sh,r*math.cos(t),r*math.sin(t)))
            fs=[(4*k+j,4*k+j+1,4*k+5+j,4*k+4+j) for k in range(2) for j in range(3)]+[(0,3,2,1),(8,9,10,11)]
            mesh(vs,fs,'rubber',smooth=30)
    s=1
    lathe('rim',[(-.13,.292),(-.05,.285),(.02,.285),(.07,.288),(.120,.296),(.138,.305),(.146,.300),(.136,.287),(.10,.276),(.07,.262)] if not drive else [(-.13,.292),(.10,.288),(.125,.296),(.140,.305),(.146,.300),(.136,.287),(.03,.278),(-.02,.262)],(0,0,0),seg=72,sm=40)
    # disc with ten hand holes built as spokes ring
    x0=.095 if not drive else -.02; H=10; ri,ro,rh=.135,.268,.205; n=120; vs=[];fs=[]
    prof=[(ro,x0-.02),(.245,x0+.0),(.225,x0+.012),(.185,x0+.022),(.160,x0+.020),(ri-.02,x0+.012)]
    for i in range(n):
        t=2*math.pi*i/n
        for r,x in prof: vs.append((x,r*math.cos(t),r*math.sin(t)))
    k=len(prof)
    for i in range(n):
        ph=(i%12); hole=3<=ph<=8
        for j in range(k-1):
            if hole and j==1 or (hole and j==2): continue
            a,b=i,(i+1)%n; fs.append((a*k+j,b*k+j,b*k+j+1,a*k+j+1))
    mesh(vs,fs,'rim',[('SOLIDIFY',dict(thickness=.012,offset=-1.))],smooth=40)
    lathe('drum',[(x0-.10,.27),(x0-.055,.27),(x0-.05,.12)],(0,0,0),seg=36)
    if drive: lathe('chassis',[(x0+.01,.135),(x0+.11,.130),(x0+.135,.115),(x0+.145,.06),(x0+.145,.0001)],(0,0,0),seg=36)
    else: lathe('chrome',[(x0+.01,.125),(x0+.045,.122),(x0+.055,.085),(x0+.062,.080),(x0+.075,.070),(x0+.078,.0001)],(0,0,0),seg=40)
    for i in range(10):
        t=2*math.pi*(i+.5)/10; y,z=.1675*math.cos(t),.1675*math.sin(t); cyl('nut',(x0+.018,y,z),(x0+.052,y,z),.0165,seg=6); cyl('nut',(x0+.05,y,z),(x0+.066,y,z),.010,seg=10)
    cyl('steel',(x0+.02,.225,.02),(x0+.075,.235,.022),.005,seg=6)
    for q in (.99,): 
        for i in range(36): pass
    finish(name)
if __name__=='__main__':
    for f in (vard,hamn,lyng,chassis): f()
    wheel('wheel_front',False); wheel('wheel_drive',True)

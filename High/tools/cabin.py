# Blender: three driver environments in cockpit space (eye at the origin, x right, y up, z back), occlusion baked into vertex colours
import sys,os,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,bmesh,numpy as np
import truck as K
from truck import *
K.BEND[0]=0.
rs=np.random.default_rng(5)
def grid(n,P,mods=(),smooth=55,out=None):
    a=len(P);b=len(P[0]); return mesh([tuple(p) for r in P for p in r],[(i*b+j,i*b+j+1,(i+1)*b+j+1,(i+1)*b+j) for i in range(a-1) for j in range(b-1)],n,mods,smooth,out=out)
def ring(n,outer,inner,z0,z1,b=.004,seg=3):
    k=len(outer); vs=[(x,y,z0) for x,y in outer]+[(x,y,z0) for x,y in inner]+[(x,y,z1) for x,y in outer]+[(x,y,z1) for x,y in inner]; fs=[]
    for i in range(k):
        j=(i+1)%k; fs+=[(i,j,k+j,k+i),(2*k+i,3*k+i,3*k+j,2*k+j),(i,2*k+i,2*k+j,j),(k+i,k+j,3*k+j,3*k+i)]
    return mesh(vs,fs,n,[('BEVEL',dict(width=b,segments=seg,limit_method='ANGLE',angle_limit=.6))] if b else [],smooth=40)
def rrect(w,h,r,n=6,cx=0,cy=0):
    p=[]
    for sx,sy,a0 in ((1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)):
        for i in range(n+1): a=math.radians(a0+90*i/n); p.append((cx+sx*(w/2-r)+r*math.cos(a),cy+sy*(h/2-r)+r*math.sin(a)))
    return p
def place(f,pos,rot=(0,0,0)):
    k=len(parts); f(); M=Matrix.Translation(B(*pos))@Matrix(((1,0,0),(0,0,-1),(0,1,0))).to_4x4()@Euler(rot,'YXZ').to_matrix().to_4x4()@Matrix(((1,0,0),(0,0,1),(0,-1,0))).to_4x4()
    for o in parts[k:]: o.data.transform(M)
def button(x,y,z,w,h,glyph=True,m='key'):
    box(m,(x,y,z),(w,h,.012),.003,seg=2)
    if glyph:
        k=rs.integers(0,4); g=min(w,h)*.42
        if k==0: box('glyph',(x,y,z+.0063),(g,.0014,.0006),0); box('glyph',(x,y+g*.3,z+.0063),(g*.6,.0014,.0006),0); box('glyph',(x,y-g*.3,z+.0063),(g*.8,.0014,.0006),0)
        elif k==1: tube('glyph',[(x-g*.4,y-g*.3,z+.0063),(x,y+g*.4,z+.0063),(x+g*.4,y-g*.3,z+.0063)],.0007,4)
        elif k==2: lathe('glyph',[(0,g*.36),(.0006,g*.44)],(x,y,z+.006),(0,0,1),14)
        else: box('glyph',(x-g*.25,y,z+.0063),(.0014,g*.8,.0006),0); box('glyph',(x+g*.2,y,z+.0063),(g*.45,.0014,.0006),0)
def knob(x,y,z,r,m='key'):
    lathe('trim',[(0,r*1.18),(.004,r*1.18),(.006,r*1.06)],(x,y,z),(0,0,1),36); lathe(m,[(0,r),(.020,r*.94),(.023,r*.86),(.024,.0001)],(x,y,z),(0,0,1),36)
    for i in range(24): a=i*math.pi/12; box('black',(x+r*.975*math.cos(a),y+r*.975*math.sin(a),z+.011),(.0022,.0022,.016),0)
    box('glyph',(x,y+r*.62,z+.0243),(.0018,r*.4,.0006),0)
def vent(cx,cy,w,h,n=7,round_=False):
    if round_:
        r=h/2; lathe('trim',[(-.01,r*1.10),(.006,r*1.12),(.010,r*1.04),(.004,r*.96)],(cx,cy,0),(0,0,1),40); lathe('black',[(-.012,.0001),(-.012,r)],(cx,cy,0),(0,0,1),30)
        for i in range(6): y=cy+(i-2.5)*r*.31; L=2*math.sqrt(max(0,r*r*.88-(y-cy)**2)); box('key',(cx,y,-.002),(L,.004,.018),.001,r=(.45,0,0),seg=1)
        lathe('trim',[(0,.012),(.008,.011),(.009,.0001)],(cx,cy,.0),(0,0,1),18); return
    ring('trim',rrect(w+.014,h+.014,.014,cx=cx,cy=cy),rrect(w,h,.010,cx=cx,cy=cy),-.012,.008,.002); box('black',(cx,cy,-.022),(w,h,.004),0)
    for i in range(n): box('key',(cx,cy+(i-(n-1)/2)*h/n,-.004),(w-.004,.0045,.020),.0015,r=(.42,0,0),seg=1)
    for i in (-1,0,1): box('black',(cx+i*w*.27,cy,-.014),(.004,h-.004,.014),0)
    box('trim',(cx+w*.1,cy,.006),(.022,.008,.010),.003)
def interior(T):
    name=T['name']; boxy=T['boxy']
    # dashboard skin: swept profile, wrapped round the driver
    sm=lambda a,b,t:np.clip((t-a)/(b-a),0,1)**2*(3-2*np.clip((t-a)/(b-a),0,1))
    prof=np.array(T['prof']); s=np.concatenate([[0],np.cumsum(np.hypot(*np.diff(prof,axis=0).T))]); s/=s[-1]; q=np.linspace(0,1,64)
    if boxy: pz=np.interp(q,s,prof[:,0]);py=np.interp(q,s,prof[:,1]); k=np.ones(5)/5; pz[2:-2]=np.convolve(pz,k,'valid'); py[2:-2]=np.convolve(py,k,'valid')
    else: pz=np.array([smooth_interp(t,list(zip(s,prof[:,0]))) for t in q]); py=np.array([smooth_interp(t,list(zip(s,prof[:,1]))) for t in q])
    rows=[]
    for x in np.linspace(-.575,1.775,150):
        w1=np.exp(-((x-.0)/.36)**4); w2=sm(.30,.52,x)*(1-sm(.80,1.0,x)); pas=sm(.84,1.08,x)
        front=np.clip((pz+1.0)/.30,0,1); y=py+T['hump']*w1*np.exp(-((pz+.80)/.17)**2)-.030*pas*front+ .012*math.sin(max(0,x-.2)*2.)*front
        z=pz+front*(-.05*w2+.02*w1-T['recess']*pas)+.05*(abs(x-.6)/1.2)**3*(1-front); rows.append([(x,b,a) for a,b in zip(z,y)])
    grid('soft',rows,out=(0,1,.6))
    zf=lambda x,y:max(p[2] for p in rows[int(np.clip((x+.575)/2.35*149,0,149))] if abs(p[1]-y)<.03) if any(abs(p[1]-y)<.03 for p in rows[int(np.clip((x+.575)/2.35*149,0,149))]) else -.7
    # demister slot and speaker grille on the top, seams
    for x in np.arange(-.45,1.70,.021): box('black',(x,T['prof'][1][1]+.004,T['prof'][1][0]+.02),(.013,.004,.034),.001,seg=1)
    # instrument binnacle
    o=[(-.285,-.475),(-.300,-.36),(-.285,-.262),(-.235,-.214),(-.12,-.196),(0,-.192),(.12,-.196),(.235,-.214),(.285,-.262),(.300,-.36),(.285,-.475)] if not boxy else [(-.29,-.475),(-.292,-.36),(-.290,-.262),(-.270,-.222),(-.12,-.216),(0,-.216),(.12,-.216),(.270,-.222),(.290,-.262),(.292,-.36),(.29,-.475)]
    i_=[(x*.862,(y+.345)*.80-.348) for x,y in o]
    ring('soft',o,i_,-.86,-.532,.016,4); ring('trim',[(x*1.0,(y+.345)*1.0-.345) for x,y in [(a*.895,(b+.345)*.86-.347) for a,b in o]],i_,-.560,-.5305,.003); box('black',(0,-.35,-.585),(.50,.24,.012),.004)
    # flanks of the cluster: light switch, vents
    vx=.375
    if T['round']: 
        for s_ in (-1,): place(lambda:vent(0,0,.1,.105,round_=True),(-vx,-.365,-.690),(-.10,.25,0))
    else:
        place(lambda:vent(0,0,.105,.150),(-.385,-.375,-.668),(-.12,.32,0)); place(lambda:vent(0,0,.070,.150),(.352,-.375,-.640),(-.12,-.22,0))
    place(lambda:knob(0,0,0,.024),(-.392,-.500,-.655),(-.15,.32,0))
    for i in range(3): place(lambda:button(0,0,0,.040,.026),(-.40+.0*i,-.545-.031*i,-.652),(-.15,.32,0))
    # centre stack, turned to the driver; the display itself is a live screen in the engine
    def stack():
        ring('trim' if name!='lyng' else 'gloss',rrect(.405,.262,.018),rrect(.300,.186,.006,cy=.026),.040,.098,.004); box('gloss',(0,.026,.040),(.31,.2,.05),.004); box('soft',(0,-.10,.0),(.46,.58,.12),.05)
        for sx in (-1,1):
            for i in range(5): button(sx*.176,.098-i*.036,.100,.030,.028)
        for sx in (-1,1): knob(sx*.168,-.092,.092,.021)
        for i in range(6): button((i-2.5)*.044,-.092,.098,.038,.024)
        # radio with amber display, climate row, switch rows
        box('gloss',(0,-.158,.070),(.372,.062,.05),.008); box('amberscreen',(0,-.153,.0955),(.17,.026,.001),0); knob(-.150,-.158,.094,.015); knob(.150,-.158,.094,.015)
        for i in range(5): button((i-2)*.030,-.180,.093,.025,.010,False)
        for i in range(3): knob((i-1)*.118,-.236,.070,.030)
        for i in range(2): button((i-.5)*.118,-.236,.066,.034,.022)
        for r in range(2):
            for i in range(7): button((i-3)*.050,-.300-r*.040,.062,.043,.033,m='key' if not(r==0 and i==3) else 'redkey')
    place(stack,(.548+T['dx'],-.381,-.682),(-.04,-.38,0))
    place(lambda:vent(0,0,.062,.165),(.805+T['dx'],-.375,-.640),(-.08,-.30,0)) if not T['round'] else place(lambda:vent(0,0,.1,.10,round_=True),(.83,-.36,-.650),(-.08,-.25,0))
    # passenger side: trim strip, lid, vent, tray on the top
    zp=-.70-T['recess']
    grid('strip',[[(x,-.405+y,zp+.030-abs(y)*.25-.01*math.sin((x-1.0)*3)) for y in np.linspace(-.016,.016,5)] for x in np.linspace(.93,1.72,30)],[('SOLIDIFY',dict(thickness=.012,offset=-1.))],out=(0,0,1))
    place(lambda:vent(0,0,.17,.075,4) if not T['round'] else vent(0,0,.1,.095,round_=True),(1.60,-.345,zp+.03),(-.05,-.10,0))
    ring('soft',rrect(.66,.24,.03,cx=1.28,cy=-.57),rrect(.645,.225,.026,cx=1.28,cy=-.57),zp-.02,zp+.036,.003); box('soft',(1.28,-.57,zp+.015),(.64,.22,.03),.012); box('trim',(1.28,-.49,zp+.036),(.10,.014,.014),.005)
    yt=T['tray']; ring('rubber',rrect(.62,.27,.04,cx=1.05,cy=0),rrect(.585,.235,.03,cx=1.05,cy=0),0,.012,.004)
    o_=parts[-1]; o_.data.transform(Matrix.Translation(B(0,yt,-.955))@Matrix.Rotation(math.radians(-90),4,'X')@Matrix(((1,0,0),(0,0,-1),(0,1,0))).to_4x4().inverted() if False else Matrix.Identity(4))
    for v in o_.data.vertices: x,yy,zz=v.co.x,-v.co.y,v.co.z; v.co=B(x,yt+yy,-.955+zz)
    # floor console, gear lever, park brake
    box('soft',(.60,-.98,-.42),(.44,.62,.60),.05); box('trim',(.60,-.665,-.40),(.30,.012,.40),.01); lathe('rubber',[(0,.055),(.02,.05),(.05,.03),(.06,.02)],(.56,-.66,-.36),(0,1,0),24); tube('trim',[(.56,-.62,-.36),(.555,-.55,-.355)],.009); box('leather',(.553,-.52,-.352),(.045,.085,.05),.018,seg=5)
    lathe('key',[(0,.05),(.075,.046),(.08,.0001)],(.70,-.66,-.30),(0,1,0),30)
    # lower dash, knee panel, column shroud and stalks
    box('soft',(0,-.60,-.66),(.44,.20,.22),.05); box('key',(0,-.455,-.52),(.17,.115,.24),.035,r=(-.418,0,0),seg=5)
    for s_ in (-1,1):
        tube('key',[(s_*.075,-.425,-.52),(s_*.17,-.405,-.50),(s_*.262,-.385,-.475)],.0085); lathe('key',[(-.030,.011),(-.02,.0145),(.028,.0135),(.034,.009),(.035,.0001)],(s_*.262,-.385,-.475),(s_,.12,.12),16)
        for i in range(3): lathe('glyph',[(0,.0147),(.0012,.0147)],(s_*(.262+.006*i),-.385+.001*i,-.475+.001*i),(s_,.12,.12),16)
    # driver door: sill, armrest with switches, handle, panel, pocket
    def door(s_):
        x=-.605 if s_<0 else 1.785; i=-s_
        rows=[[(x+i*px,py,z) for px,py in [(-.02,-.175),(.018,-.178),(.040,-.200),(.036,-.26),(.030,-.33),(.050,-.40),(.056,-.70),(.045,-1.1),(.04,-1.33)]] for z in np.linspace(-1.12,.70,40)]
        grid('soft',rows,out=(i,.3,0)); box('trim',(x+i*.040,-.215,-.35),(.008,.010,1.25),.003)
        # armrest
        vs=[]
        for z in np.linspace(-.86,.30,24):
            t=(z+.86)/1.16; w=.085+.03*math.sin(math.pi*min(1,t*1.4)); yy=-.352-.02*t; vs.append([(x+i*.02,yy-.085,z),(x+i*(w*.9),yy-.080,z),(x+i*(w+.028),yy-.045,z),(x+i*(w+.03),yy-.010,z),(x+i*(w+.012),yy+.006,z),(x+i*.03,yy+.008,z)])
        grid('leather',vs,out=(i*.3,1,0)); 
        if s_<0:
            box('gloss',(x+.075,-.343,-.60),(.080,.010,.30),.006); 
            for r in range(3):
                for c in (0,1): place(lambda:button(0,0,0,.030,.046),(x+.057+c*.036,-.335,-.68+r*.058),(-math.pi/2+.10,0,0))
            place(lambda:knob(0,0,0,.021),(x+.075,-.337,-.50),(-math.pi/2,0,0))
        tube('trim',[(x+i*.045,-.29,.05),(x+i*.085,-.285,.0),(x+i*.085,-.285,-.12),(x+i*.045,-.29,-.17)],.008)
        ring('soft',rrect(.42,.20,.05,cx=0,cy=-.80),rrect(.38,.16,.04,cx=0,cy=-.80),0,.03,.008)
        o=parts[-1]
        for v in o.data.vertices: a,b_,c=v.co.x,-v.co.y,v.co.z; v.co=B(x+i*(.055+b_),c,a-.30)
        # A pillar trim: follows the raked screen edge, assist handle, B pillar
        rows=[]
        for t in np.linspace(0,1,26):
            y=-.26+.86*t; z=-1.185+.235*t+.02*t*t; cx=x+i*(.028+.0*t); r=.062-.012*t; rows.append([(cx+i*r*1.05*math.cos(a)*(1. if math.cos(a)>0 else .6),y,z+r*1.25*math.sin(a)) for a in np.linspace(0,2*math.pi,18)])
        grid('pillar',rows,out=None); tube('leather',[(x+i*.075,-.20,-1.06),(x+i*.125,-.155,-1.03),(x+i*.125,.12,-.965),(x+i*.075,.17,-.955)],.0145,12)
        for yy in (-.20,.17): lathe('key',[(0,.024),(.01,.022),(.014,.0001)],(x+i*.066,yy,-1.058 if yy<0 else -.952),(i,0,.3),18)
        box('pillar',(x+i*.02,.14,.62),(.13,1.05,.30),.045); box('pillar',(x+i*.018,.47,-.16),(.10,.13,1.75),.035)
        box('rubber',(x-i*.004,-.170,-.25),(.02,.02,1.55),.005)
        for yy in np.linspace(.0,.32,2): pass
    door(-1); door(1)
    # header: lining, visors, storage lids, tachograph and lamp console
    rows=[[(x,y+.025*math.cos((x-.59)*1.2)-.025,z) for y,z in [(.395,-1.02),(.385,-.985),(.405,-.90),(.455,-.80),(.54,-.62),(.575,-.35),(.585,.2),(.58,.75)]] for x in np.linspace(-.60,1.78,40)]
    grid('lining',rows,out=(0,-1,0)); box('lining',(.59,.425,-1.045),(2.38,.075,.06),.025,nx=8)
    for cx in (0,1.18): 
        box('visor',(cx,.412,-.945),(.92,.016,.165),.007,r=(-.62,0,0)); box('visorclip',(cx-.40,.425,-1.0),(.03,.02,.02),.005); box('visorclip',(cx+.40,.425,-1.0),(.03,.02,.02),.005)
    ring('lining',rrect(.94,.17,.03,cx=.59,cy=.0),rrect(.90,.13,.02,cx=.59,cy=.0),0,.012,.004)
    o=parts[-1]
    for v in o.data.vertices: a,b_,c=v.co.x,-v.co.y,v.co.z; v.co=B(a,.505-.012+c*.42-b_,-.70-c*.9)
    def over():
        box('key',(0,0,0),(.52,.11,.05),.014); box('gloss',(-.12,.0,.026),(.20,.062,.004),.003); box('amberscreen',(-.13,.010,.029),(.10,.020,.001),0)
        for i in range(4): button(.03+i*.045,.016,.028,.038,.026); button(.03+i*.045,-.022,.028,.038,.026)
        for s_ in (-1,1): button(-.045+s_*.0,-.02,.03,.03,.01,False)
    place(over,(.10,.500,-.775),(.62,0,0))
    for cx in (.0,1.18): lathe('lampglass',[(0,.0001),(.002,.035),(.0,.042),(-.01,.046)],(cx,.548,-.45),(0,-1,0),26)
    # rear wall, bunk edge and passenger seat for side glances
    box('lining',(.59,.0,.98),(2.42,1.7,.06),.02); box('cloth',(.59,-.62,.72),(2.36,.16,.50),.06); box('cloth',(1.18,-.52,.22),(.52,.92,.17),.07); box('cloth',(1.18,-.86,-.05),(.52,.18,.56),.07); box('cloth',(1.18,.06,.24),(.30,.22,.11),.05)
    box('floor',(.59,-1.30,-.1),(2.46,.06,2.4),.02)
    # firewall and footwell under the dashboard
    box('floor',(.59,-1.02,-1.10),(2.46,.62,.05),.01); box('floor',(1.18,-1.20,-.98),(1.1,.05,.34),.01,r=(.55,0,0)); box('rubber',(1.18,-1.262,-.45),(.62,.012,.70),.004)
    # seat bolster below the view and driver's knees
    box('cloth',(0,-.88,.20),(.54,.20,.56),.07)
    for s_ in (-1,1):
        tube('jeans',[(s_*.13,-.70,.36),(s_*.17,-.655,.02),(s_*.18,-.72,-.30),(s_*.17,-1.15,-.42)],.085,16)
    # outer pillars seen past the glass: wiper cowl
    grid('black',[[(x,-.335-.02*j,-1.235-.05*j) for j in range(4)] for x in np.linspace(-.60,1.78,12)],out=(0,1,0))
def wheel(T):
    # local to the hub: wheel plane XY, driver at +z
    R=.224; name=T['name']; pts=[]
    for i in range(120):
        a=2*math.pi*i/120; g=.0185+.0035*sum(math.exp(-(((a-c+math.pi)%(2*math.pi)-math.pi)/.42)**2) for c in (math.radians(20),math.radians(160)))
        r=R; y=r*math.sin(a); x=r*math.cos(a)
        if T['flat'] and y<-.185: y=-.185-(-y-.185)*.35
        pts.append((x,y,g))
    seg=20; vs=[];n=len(pts)
    for i,(x,y,g) in enumerate(pts):
        d=math.hypot(x,y); ux,uy=x/d,y/d
        for k in range(seg): b=2*math.pi*k/seg; vs.append((x+ux*g*math.cos(b),y+uy*g*math.cos(b),g*1.08*math.sin(b)))
    fs=[(i*seg+k,((i+1)%n)*seg+k,((i+1)%n)*seg+(k+1)%seg,i*seg+(k+1)%seg) for i in range(n) for k in range(seg)]
    mats=T['rim']; 
    if mats=='two':
        up=[f for f in fs if 20<=f[0]//seg<40 or 80<=f[0]//seg<100]; mesh(vs,[f for f in fs if f not in set(up)],'rimleather',smooth=70); mesh(vs,up,'rimwood',smooth=70)
    else: mesh(vs,fs,'rimleather',smooth=70)
    # stitching along the inner side
    for i in range(0,360,3):
        a=math.radians(i); x,y=(R-.0165)*math.cos(a),(R-.0165)*math.sin(a)
        if T['flat'] and y<-.17: continue
        box('stitch',(x,y,.0125),(.0014,.0065,.0014),0,r=(0,0,a+.35),seg=1)
    # airbag pad
    p=[(-.098,.052),(-.080,.076),(0,.084),(.080,.076),(.098,.052),(.092,-.045),(.062,-.090),(0,-.102),(-.062,-.090),(-.092,-.045)]
    if T['boxy']: p=[(-.105,.060),(-.095,.072),(.095,.072),(.105,.060),(.105,-.062),(.095,-.075),(-.095,-.075),(-.105,-.062)]
    prism('softpad',p,-.020,.034,.020,seg=6); prism('trim',[(x*1.07,y*1.07) for x,y in p],-.022,.012,.005); ring('black',[(x*.93,y*.93) for x,y in p],[(x*.915,y*.915) for x,y in p],.0325,.0345,0)
    lathe('trim',[(0,.017),(.0025,.0165),(.003,.014)],(0,0,.0335),(0,0,1),28); box('trim',(0,0,.0355),(.004,.020,.002),.0005); box('trim',(0,0,.0355),(.018,.004,.002),.0005,r=(0,0,.5))
    def sp(s_):
        rows=[]
        for t in np.linspace(0,1,10): x=.085+.128*t; h=.030-.010*math.sin(math.pi*t*.8); rows.append([(s_*x,.012+yy,.012-.012*t+dz) for yy,dz in [(-h,-.008),(-h*.9,.006),(0,.010),(h*.9,.006),(h,-.008),(0,-.014),(-h,-.008)]])
        grid('soft',rows,out=None); 
        ring('trim',rrect(.078,.050,.014,cx=s_*.140,cy=.012),rrect(.070,.042,.011,cx=s_*.140,cy=.012),.004,.0215,.002); 
        for k,(dx,dy,w,h) in enumerate([(-.017,.010,.030,.017),(.017,.010,.030,.017),(-.017,-.010,.030,.017),(.017,-.010,.030,.017)]): button(s_*.140+dx,.012+dy,.0165,w,h)
        # lower metal spokes
        q=[(s_*.045,-.080),(s_*.072,-.070),(s_*.150,-.165),(s_*.120,-.190)]; prism('trim',q,-.006,.010,.006)
    if name!='hamn': both(sp)
    else:
        both(lambda s_:(sp(s_)))
def save(name,bake=True,light=True):
    dg=bpy.context.evaluated_depsgraph_get(); objs=[]
    for o in list(parts):
        me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.set_sharp_from_angle(angle=math.radians(o['smooth'])); 
        while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
        q=bpy.data.objects.new('x',me); bpy.context.scene.collection.objects.link(q); objs.append(q)
    for o in parts: bpy.data.objects.remove(o)
    parts.clear(); bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]; bpy.ops.object.join(); o=bpy.context.view_layer.objects.active; o.name=name; me=o.data
    c=me.color_attributes.new('Color','BYTE_COLOR','CORNER'); me.color_attributes.active_color=c; me.attributes.active_color=c
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=48; sc.cycles.device='CPU'
    if not sc.world: sc.world=bpy.data.worlds.new('w')
    sc.world.light_settings.distance=1.1
    extra=[]
    if light: # closed shell so that daylight comes only through the glazing
        def wall(vs): m=bpy.data.meshes.new('w'); m.from_pydata([B(*v) for v in vs],[],[(0,1,2,3)]); w=bpy.data.objects.new('w',m); sc.collection.objects.link(w); extra.append(w)
        wall([(-.7,.62,-1.3),(1.9,.62,-1.3),(1.9,.62,1.),(-.7,.62,1.)]); wall([(-.7,-1.3,-1.3),(1.9,-1.3,-1.3),(1.9,-.36,-1.3),(-.7,-.36,-1.3)])
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    if bake: bpy.ops.object.bake(type='AO',target='VERTEX_COLORS')
    for w in extra: bpy.data.objects.remove(w)
    bpy.ops.export_scene.gltf(filepath=f'{OUT}/{name}.glb',use_selection=True,export_materials='EXPORT',export_apply=True,export_vertex_color='ACTIVE',export_all_vertex_colors=False)
    print('##',name,len(me.polygons)); bpy.data.objects.remove(o)
TYPES=[
 dict(name='vard',boxy=False,round=False,dx=0.,hump=.045,recess=.10,flat=False,rim='one',tray=-.262,prof=[(-1.29,-.345),(-1.22,-.318),(-1.05,-.285),(-.90,-.268),(-.80,-.272),(-.735,-.296),(-.700,-.340),(-.690,-.42),(-.700,-.52),(-.72,-.66),(-.80,-.92)]),
 dict(name='hamn',boxy=True,round=True,dx=.02,hump=.0,recess=.05,flat=False,rim='two',tray=-.262,prof=[(-1.29,-.340),(-1.22,-.300),(-1.20,-.270),(-.80,-.262),(-.735,-.275),(-.700,-.315),(-.680,-.50),(-.690,-.54),(-.73,-.56),(-.75,-.90)]),
 dict(name='lyng',boxy=False,round=False,dx=-.012,hump=.02,recess=.16,flat=True,rim='one',tray=-.268,prof=[(-1.29,-.360),(-1.20,-.335),(-1.02,-.300),(-.86,-.272),(-.76,-.268),(-.700,-.285),(-.672,-.318),(-.690,-.37),(-.725,-.45),(-.735,-.60),(-.80,-.92)]),
]
w=os.environ.get('WHAT','vard hamn lyng').split()
for T in TYPES:
    if T['name'] in w: interior(T); save('cab_'+T['name']); wheel(T); save('helm_'+T['name'],light=False)

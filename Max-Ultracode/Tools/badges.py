"""Raised die-cut logos, proportional spacing and bevels. Outline by Golos Text (OFL)."""
from fontTools.ttLib import TTFont
from fontTools.pens.basePen import BasePen
from scipy.spatial import Delaunay
from pathlib import Path
import numpy as np
from struct import pack

class Outline(BasePen):
    def __init__(self,glyphs):
        super().__init__(glyphs)
        self.loops=[]
    def _moveTo(self,p):
        self.loops.append([np.array(p,dtype=float)])
    def _lineTo(self,p):
        self.loops[-1].append(np.array(p,dtype=float))
    def _qCurveToOne(self,p,q):
        a,b,c=self.loops[-1][-1],np.asarray(p),np.asarray(q)
        count=max(2,int(np.ceil(.2*np.linalg.norm(a+c-2*b)**.5)))
        for j in range(1,count+1):
            t=j/count
            self._lineTo(a*(1-t)**2+2*t*(1-t)*b+c*t*t)
    def _closePath(self):
        points=np.asarray(self.loops[-1])
        self.loops[-1]=points[np.linalg.norm(points-np.roll(points,1,axis=0),axis=1)>1.]

def mesh(paths):
    for attempt in range(16):
        points=np.concatenate(paths)
        tri=Delaunay(points)
        adj=tri.vertex_neighbor_vertices
        missed=0
        new=[]
        i=0
        for path in paths:
            curve=[]
            for j in range(len(path)):
                k=i+j
                end=i+(j+1)%len(path)
                curve.append(points[k])
                if end not in adj[1][adj[0][k]:adj[0][k+1]]:
                    curve.append(.5*(points[k]+points[end]))
                    missed+=1
            new.append(np.array(curve))
            i+=len(path)
        if not missed: break
        paths=new
    else: raise ValueError('Could not retain all edge constraints')
    # Winding parity rejects the triangular fans in the counters.
    mid=points[tri.simplices].mean(axis=1)
    x,y=mid.T
    keep=np.zeros(len(mid),dtype=bool)
    for path in paths:
        for (u,v),(s,t) in zip(path,np.roll(path,-1,axis=0)):
            if abs(t-v)>1e-8:
                keep^=((y>v)!=(y>t))&(x<(u+(s-u)*(y-v)/(t-v)))
    return paths,tri.simplices[keep]

font=TTFont('Source/Fonts/GolosText.ttf')
table=font.getBestCmap()
with open(Path('Source/Textures/relief.dat'),'wb') as out:
    for label,space,thick,width in [('VELDRA',430,748,1.03),('ROVANT',310,715,1),
        ('BRANNAR',291,767,.924),('S540',76,717,1.19),('I460',73,651,1.15),('T600',86,794,1.16)]:
        glyphs=font.getGlyphSet(location={'wght':thick})
        x=0
        slant=.198 if label[-1]=='0' else 0
        parts=[]
        for c in label:
            glyph=glyphs[table[ord(c)]]
            pp=Outline(glyphs)
            glyph.draw(pp)
            polys=[path@np.array([[width,0],[slant,1]])+[x,0] for path in pp.loops]
            parts.append(mesh(polys))
            x+=glyph.width*width+space
        allpoints=np.concatenate([np.concatenate(curves) for curves,_ in parts])
        center=np.array([.5*(allpoints[:,0].min()+allpoints[:,0].max()),350])
        out.write(pack('<i',len(parts)))
        for curves,tri in parts:
            out.write(pack('<ii',len(curves),len(tri)))
            for path in curves:
                out.write(pack('<i',len(path)))
                out.write(((path-center)/700.).astype('<f4').tobytes())
            out.write(tri.astype('<i4').tobytes())
        print(label,len(allpoints),'points',round((x-space)/700.,2))

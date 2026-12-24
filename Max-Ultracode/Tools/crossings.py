"""Audit approximate lateral and vertical clearances of the farm roads using
the same topography file as the in-game chart. Regenerate it with -- atlas."""
import numpy as np
from scipy.spatial import cKDTree
import ast,re
survey=open("Tools/flur.py",encoding="utf-8").read()
power=[(pos+sl*d,d) for pos,sl in [(16774,-.37),(18069,.19),(20945,-.58),(23371,.25)] for d in [-715,-429,-143,143,429,715]]
def table(name):return ast.literal_eval(re.search(name+r"=(\[.*?\])",survey,re.S)[1])
g=np.fromfile("Temp/topography.bin",'<f4').reshape(3000,1057,5)
cloud=g[1470:2450].reshape(-1,5)
spatial=cKDTree(cloud[:,:2])
p=np.genfromtxt("Temp/path.csv",delimiter=",",names=True)
def place(s,d):
 j=round(s/10);k=np.argmin(abs(g[j,:,4]-d))
 return g[j,k,:2]
def route(t):
 i=t//10
 return np.array([np.interp(t,p['station'],p[x])for x in ['x','z','y','fx','fz']])
bridges=[(16522,.188),(17220,.19/.976),(17368,.188),(18736,-.258),(19575,.44),(20526,-.34),(21688,.198),(22814,.188)]
points=np.array([-1080,-900,-740,-610,-500,-400,-290,-200,-125,-80,-55,0,55,80,125,200,290,400,500,610,740,900,1080])
def crossing(t,a):
 x,z,y,fx,fz=route(t);f=np.array([fx,fz]);f/=np.linalg.norm(f)
 r=np.array([-f[1],f[0]])
 pos=np.array([x,z])
 u=f*a+r
 n=np.array([-u[1],u[0]])/np.linalg.norm(u)
 if t==17220:u/=np.linalg.norm(u)
 return pos,u,n,y
lifts={16522:(-93,88),17220:(0,0),17368:(-112,-31),18736:(-74,-37),19575:(-81,131),20526:(154,-125),21688:(74,-103),22814:(-74,-37)}
def bend(t,x):
 f=np.clip((np.abs(x)-160)/506,0,1)
 return np.where(x<0,lifts[t][0],lifts[t][1])*f*f*(3-2*f)
print("        "+''.join('%5d'%x for x in points))
paths={}
for t,a in bridges:
 pos,u,n,y=crossing(t,a)
 nodes=pos+u*points[:,None]+n*bend(t,points)[:,None]
 x=np.arange(-965,966,4)
 path=pos+u*x[:,None]+n*bend(t,x)[:,None]
 for k,v in paths.items():
  gdist=cKDTree(v).query(path)[0]
  if gdist.min()<90:print("!!",k,t,gdist.min(),x[gdist.argmin()])
 paths[t]=path
 sites=cloud[spatial.query(nodes)[1]]
 print(t,'%2d'%y,''.join('%5d'%round(x-y)for x in sites[:,2]))
 for typ,locations,margin in [('yard',table("farms"),83),('rotor',table("turbines"),53),('pylon',power,36)]:
  for s,d,*_ in locations:
   span=place(s,d)-pos
   dist=span@n
   along=span@u/(u@u)
   dist-=bend(t,along)
   if abs(dist)<margin and abs(along)<1218:print('   ',typ,round(s),d,'at x',round(along),'offset',round(dist))

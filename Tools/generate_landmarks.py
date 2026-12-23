"""Generate original low-poly landmark data, in Unity local X/Y/Z metres.
No external assets needed. Run from any directory with Python 3.
"""
import json, math
from pathlib import Path
from collections import defaultdict
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Assets/Resources/Landmarks'
OUT.mkdir(parents=True,exist_ok=True)
PALETTE={
 'concrete':'#a0a6a6','plinth':'#737d7e','cream':'#e5dfcd','white':'#f3f0e2',
 'slate':'#52636b','glass':'#537d8a','dark':'#26383e','orange':'#e85f34',
 'red':'#a63e30','gold':'#e0b358','green':'#397b67','green2':'#69a078',
 'stone':'#878581','tile':'#bcb1a0','terracotta':'#994b33','roof':'#78372a',
 'wood':'#775443','fish':'#a6c4c8','fish2':'#739ca7','ice':'#dce8ed','leaf':'#638a49',
 'ivory':'#e6e2d6','shadow':'#c0bbad','bronze':'#86704c','lantern':'#ffb94f',
 'black':'#303539','paver':'#c9bda8','blue':'#328a9e'
}
def rgb(h): return [int(h[i:i+2],16)/255 for i in (1,3,5)]
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def add(a,b):return tuple(x+y for x,y in zip(a,b))
def mul(a,s):return tuple(x*s for x in a)
def dot(a,b):return sum(x*y for x,y in zip(a,b))
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def unit(a):return mul(a,1/math.sqrt(dot(a,a)))
class Group:
 def __init__(self,name,title='',desc=''):
  self.name=name;self.title=title;self.desc=desc;self.mesh=defaultdict(lambda:[[],[]]);self.boxes=[];self.labels=[];self.lights=[]
 def face(self,m,ps,outer=None):
  if outer is not None and dot(cross(sub(ps[1],ps[0]),sub(ps[2],ps[0])),outer)<0:ps=list(reversed(ps))
  vs,ts=self.mesh[m];n=len(vs)//3
  for p in ps:vs.extend(round(q,4) for q in p)
  for j in range(1,len(ps)-1):
   normal=cross(sub(ps[j],ps[0]),sub(ps[j+1],ps[0]))
   if dot(normal,normal)>1e-12:ts.extend([n,n+j,n+j+1])
 def box(self,m,p,s,solid=False,angle=0):
  x,y,z=(v/2 for v in s); a=math.radians(angle)
  def at(v):
   u,w,k=v;return add(p,(u*math.cos(a)+k*math.sin(a),w,-u*math.sin(a)+k*math.cos(a)))
  pts=[at(v) for v in [(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)]]
  for ids in [(0,1,2,3),(4,5,6,7),(0,4,7,3),(1,5,6,2),(0,1,5,4),(3,2,6,7)]:
   ps=[pts[i] for i in ids];mid=mul(tuple(map(sum,zip(*ps))),.25)
   self.face(m,ps,sub(mid,p))
  if solid:self.boxes.append(dict(position=p,size=s,yaw=angle))
 def ring(self,m,rings,cap=True):
  # each ring is ordered increasing angle in the XZ plane
  n=len(rings[0])
  for a,b in zip(rings,rings[1:]):
   for i in range(n):
    j=(i+1)%n;self.face(m,[a[i],b[i],b[j],a[j]])
  if cap:
   self.face(m,rings[0],(0,-1,0));self.face(m,rings[-1],(0,1,0))
 def cylinder(self,m,p,rx,rz,height,n=12,top=1):
  x,y,z=p
  self.ring(m,[[(x+rx*factor*math.cos(2*math.pi*i/n),yy,z+rz*factor*math.sin(2*math.pi*i/n)) for i in range(n)] for yy,factor in [(y-height/2,1),(y+height/2,top)]])
 def sphere(self,m,p,s,n=12,k=6):
  # ellipsoid with flat facets, triangular poles
  def pt(j,i):
   t=math.pi*j/k; a=2*math.pi*i/n
   return add(p,(s[0]*math.sin(t)*math.cos(a)/2,-s[1]*math.cos(t)/2,s[2]*math.sin(t)*math.sin(a)/2))
  for j in range(k):
   for i in range(n):
    ps=[pt(j,i),pt(j+1,i),pt(j+1,i+1),pt(j,i+1)]
    if j==0:ps=ps[:3]
    elif j==k-1:ps=[ps[0],ps[1],ps[3]]
    self.face(m,ps,sub(mul(tuple(map(sum,zip(*ps))),1/len(ps)),p))
 def tube(self,m,pts,radii,n=9):
  rings=[]
  for i,p in enumerate(pts):
   t=unit(sub(pts[min(i+1,len(pts)-1)],pts[max(0,i-1)]))
   axis=(0,0,1) if abs(dot(t,(0,0,1)))<.85 else (1,0,0)
   u=unit(cross(t,axis));v=cross(u,t)
   rings.append([add(p,add(mul(u,radii[i]*math.cos(2*math.pi*j/n)),mul(v,radii[i]*math.sin(2*math.pi*j/n)))) for j in range(n)])
  for a,b in zip(rings,rings[1:]):
   for j in range(n):
    k=(j+1)%n
    self.face(m,[a[j],b[j],b[k],a[k]])
 def roof(self,m,x,z,y,w,d,h):
  # layered hipped/pitched roof; corners lift subtly, inspired by Javanese/Balinese roofs.
  def ring(v,ww,dd,lift):
   return [(x+u*ww,y+v+(lift if abs(u)==abs(k)==1 else 0),z+k*dd) for u,k in [(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1),(0,-1),(1,-1)]]
  rings=[ring(0,w,d,.12*h),ring(.12*h,w*.94,d*.94,.06*h),ring(.55*h,w*.68,d*.54,.025*h),ring(h,w*.40,d*.07,0)]
  self.ring(m,rings,False)
  self.face(m,rings[-1],(0,1,0))
  # fascia, ridge and fine ribs
  for i,a in enumerate(rings[0]):
   b=rings[0][(i+1)%8]; self.tube('roof',[a,b],[.075,.075],6)
  self.box('roof',(x,y+h+.06,z),(w*.86,.13,.22))
 def label(self,text,p,width,height=.5):self.labels.append(dict(text=text,position=p,width=width,height=height))
 def light(self,p):self.lights.append(dict(position=p))
 def data(self):
  return dict(name=self.name,title=self.title,description=self.desc,meshes=[dict(material=m,color=rgb(PALETTE[m]),vertices=v,triangles=t) for m,(v,t) in self.mesh.items()],colliders=self.boxes,labels=self.labels,lights=self.lights)
def write(name,groups):
 (OUT/(name+'.json')).write_text(json.dumps(dict(groups=[g.data() for g in groups]),separators=(',',':')),encoding='utf-8')

# Sentra Ikan Bulak: broad two-storey civic market, sheltered shopping bays and red-orange identity.
g=Group('GedungPasar','Sentra Ikan Bulak','Pasar dan sentra kuliner untuk mendukung keluarga nelayan serta pedagang olahan ikan di Kecamatan Bulak. Gedung dua lantai ini merupakan interpretasi low-poly.')
g.box('plinth',(0,-.20,0),(26,.76,17),True)
g.box('tile',(0,.16,0),(25.8,.08,16.8))
g.box('concrete',(0,.10,9),(25.8,.20,1.1),True)
g.box('concrete',(0,.14,10),(25.8,.18,1),True)
g.box('concrete',(0,2.2,-8),(25.8,4.1,.45),True)
for sign in [-1,1]:
 g.box('concrete',(sign*12.7,2.2,-.2),(.45,4.1,15.8),True)
for x in [-12,-8,-4,0,4,8,12]:
 # Center bay is open: avoid a post at x=0 near front entrance.
 if x!=0:g.box('slate',(x,2.25,7.4),(.42,4.1,.46),True)
 g.box('concrete',(x,2.3,-3.8),(.34,4.2,.38),True)
g.box('cream',(0,4.45,0),(26,.45,17.1))
g.box('concrete',(0,6.15,-8),(25.8,3,.4))
g.box('concrete',(0,6.2,7.9),(25.8,3.1,.45))
for side in [-1,1]:g.box('concrete',(side*12.7,6.15,0),(.45,3,16))
for x in [-10,-6,-2,2,6,10]:
 for z in [-8.24,8.16]:
  g.box('slate',(x,6.15,z),(3.25,2,.15));g.box('glass',(x,6.15,z+(.09 if z>0 else -.09)),(2.98,1.72,.08))
  g.box('cream',(x,6.15,z+(.15 if z>0 else -.15)),(.1,1.83,.08))
for x in [-12.96,12.96]:
 for z in [-5,-1,3,6]:
  g.box('glass',(x,6.1,z),(.12,1.8,2.5))
g.box('slate',(0,7.93,0),(26.5,.42,17.6))
g.box('cream',(0,8.24,0),(26,.25,17))
for z in [-8.2,8.2]:g.box('concrete',(0,8.52,z),(26,.6,.4))
for x in [-12.8,12.8]:g.box('concrete',(x,8.52,0),(.4,.6,16))
g.box('orange',(0,4.65,8.43),(25.9,.72,.42))
g.box('slate',(0,7.37,8.5),(19,.82,.24))
g.label('SENTRA IKAN BULAK',(0,7.37,8.65),18,.65)
g.label('PASAR IKAN  |  KULINER PESISIR',(0,4.65,8.67),19,.52)
g.box('slate',(0,4.0,9.35),(26.1,.23,2.3))
for x in [-11,-7,7,11]:g.box('concrete',(x,2.1,10.25),(.29,3.65,.29),True)
for x in [-10,-6,6,10]:g.box('lantern',(x,3.83,8.7),(.6,.12,.16))
g.light((-7,3.6,5));g.light((7,3.6,5))
groups=[g]
for i,x in enumerate([-9,-4.5,4.5,9]):
 k=Group('Kios_'+str(i+1),'Kios hasil laut','Contoh stan penjualan ikan dan produk olahan. Ikan yang dipajang merupakan dekorasi, bukan objek misi koleksi.')
 k.box('cream',(x,1.25,-2.3),(3.5,2.1,.25),True)
 k.box('slate',(x,.74,4.3),(3.35,1.05,1.3),True)
 k.box('white',(x,1.31,4.3),(3.5,.16,1.5))
 k.box('orange' if i%2==0 else 'blue',(x,3.15,4.28),(3.6,.46,.24))
 k.label(['IKAN SEGAR','IKAN ASAP','KERUPUK IKAN','HASIL LAUT'][i],(x,3.15,4.44),3.4,.27)
 for j in range(5):
  xx=x-1.28+.62*j
  k.box('ice',(xx,1.46,4.3),(.51,.14,.94))
  k.sphere('fish' if j%2==0 else 'fish2',(xx,1.58,4.26),(.34,.13,.59),8,4)
  k.face('fish2',[(xx,1.58,4.49),(xx-.17,1.58,4.7),(xx+.17,1.58,4.7)],(0,1,0))
 groups.append(k)
p=Group('TamanDepan','Sentra Ikan Bulak','Halaman depan dan papan identitas pasar.')
for x in [-9,9]:
 p.box('plinth',(x,.25,12.5),(5.5,.5,2.0),True)
 p.box('leaf',(x,.53,12.5),(5.3,.12,1.8))
 for j in range(5):p.sphere('green2',(x-2+j, .8,12.5),(.85,.72,.8),8,4)
p.box('orange',(-8,1,13.8),(5.5,.9,.3),True)
for x in [-10.4,-5.6]:p.box('dark',(x,.3,13.8),(.18,.6,.18))
p.label('Sentra Ikan Bulak',(-8,1,13.98),5.3,.47)
groups.append(p)
write('SentraIkanBulak',groups)

# Sanggar Agung: temple compound with pitched layered roof, masonry gate, statue court.
g=Group('KlentengUtama','Klenteng Sanggar Agung','Tempat ibadah umat Tridharma di kawasan Kenjeran. Model bergaya low-poly ini mengambil inspirasi dari perpaduan arsitektur Jawa, Bali, dan Tionghoa.')
g.box('stone',(0,.11,-5),(17,.68,12.2),True)
g.box('cream',(0,.39,-5),(16.5,.18,11.8))
for i in range(3):g.box('stone',(0,.07+i*.11,1.7-i*.39),(8,.22+i*.08,.62),True)
g.box('terracotta',(0,2.2,-10.6),(15.5,3.6,.46),True)
for s in [-1,1]:
 g.box('terracotta',(s*7.5,2.2,-5.8),(.46,3.6,9.6),True)
 # inset masonry panels and wooden shutters
 for z in [-8,-5,-2]:
  g.box('wood',(s*7.75,2.32,z),(.15,1.9,1.65))
  for j in [-.48,0,.48]:g.box('gold',(s*7.85,2.32,z+j),(.08,1.55,.07))
for x in [-6.9,-3.5,3.5,6.9]:
 g.box('stone',(x,.72,.33),(.95,.5,.95),True)
 g.cylinder('terracotta',(x,2.53,.33),.32,.32,3.22,12)
 g.box('gold',(x,4.04,.33),(.82,.24,.82))
 g.box('wood',(x,2.38,.33),(.58,3.2,.58),True)
g.box('wood',(0,4.23,-4.8),(16.6,.45,11.6))
g.box('terracotta',(0,4.48,-4.8),(17.7,.23,12.7))
g.roof('terracotta',0,-4.8,4.55,9.2,6.6,2.28)
g.box('cream',(0,6.25,-4.8),(8.5,.85,4.1))
g.roof('roof',0,-4.8,6.75,5.1,2.72,1.68)
g.box('gold',(0,8.47,-4.8),(4.4,.18,.23))
g.box('wood',(0,3.66,.73),(5.8,.66,.18))
g.label('SANGGAR AGUNG',(0,3.66,.85),5.7,.44)
# Closed doors in recessed facade, open exterior portico; no walkable shrine interior.
g.box('wood',(0,2.25,-2.0),(5.8,3.4,.3),True)
for x in [-5.7,-3.7,3.7,5.7]:
 g.box('terracotta',(x,2.24,-2.0),(1.72,3.42,.35),True)
 g.box('gold',(x,2.5,-1.8),(1.1,1.3,.06))
for x in [-1.45,1.45]:
 g.box('gold',(x,2.32,-1.8),(2.45,2.65,.06))
 g.box('wood',(x,2.32,-1.74),(2.22,2.42,.08))
 g.sphere('gold',(x*.22,2.1,-1.65),(.18,.18,.13),8,4)
for x in [-5.2,5.2]:
 g.tube('wood',[(x,4.0,.65),(x,3.45,.65)],[.025,.025],6)
 g.sphere('lantern',(x,3.14,.65),(.53,.66,.53),12,6)
 g.cylinder('gold',(x,3.49,.65),.18,.18,.12)
 g.cylinder('gold',(x,2.79,.65),.16,.16,.12)
 g.light((x,3.05,1.1))
groups=[g]
c=Group('Halaman','Halaman Sanggar Agung','Halaman dan gerbang bernuansa arsitektur Bali-Jawa. Bagian luar dapat dijelajahi dengan menghormati ruang ibadah.')
c.box('plinth',(0,-.18,1.2),(25,.58,26.6),True)
c.box('paver',(0,.08,1.2),(24.8,.10,26.4))
# unobstructed entrance, shallow approach
c.box('stone',(0,.0,14.9),(6,.18,1.1),True)
for x in [-4,4]:
 c.box('stone',(x,.65,12.4),(2.4,1.25,2.3),True)
 for j in range(5):
  c.box('terracotta',(x,1.55+j*.50,12.4),(2.0-j*.21,.54,1.8-j*.17),True)
  c.box('stone',(x,1.84+j*.50,12.4),(2.1-j*.20,.15,1.88-j*.17))
 c.box('stone',(x,4.05,12.4),(.68,.4,.72))
 for side in [-1,1]:
  c.box('stone',(x+side*.68,2.05,12.4),(.25,1.5,.30))
for x in [-9,9]:
 c.box('stone',(x,.65,12.4),(5.3,1.15,.55),True)
 c.box('terracotta',(x,1.30,12.4),(5.4,.2,.8))
for s in [-1,1]:
 c.box('stone',(s*12,.72,0),(.6,1.3,22),True)
 c.box('terracotta',(s*12,1.45,0),(.8,.22,22))
 for z in [-8,-3,2,7]:
  c.box('cream',(s*11.95,.95,z),(.91,1.7,.88))
  c.box('terracotta',(s*11.95,1.83,z),(1.05,.22,1.03))
for z in [4,6,8,10]:
 for x in [-1.6,0,1.6]:c.box('tile',(x,.14,z),(1.55,.035,1.85))
for x in [-9.8,9.8]:
 c.box('stone',(x,.28,9),(2.4,.47,2.4),True)
 c.box('leaf',(x,.56,9),(2.2,.15,2.2))
 c.cylinder('wood',(x,1.5,9),.16,.16,2)
 for dx,dz in [(0,0),(.65,0),(-.55,.35),(0,-.55)]:
  c.sphere('leaf' if dx==0 else 'green2',(x+dx,2.65,dz+9),(1.45,1.45,1.45),10,5)
groups.append(c)
# Kwan Im: ivory lotus, draped silhouette, serene face and folded hands.
s=Group('PatungKwanIm','Patung Dewi Kwan Im','Representasi sederhana patung Dewi Kwan Im, ikon Sanggar Agung. Bentuk dan skala disederhanakan untuk diorama.')
# off the main walking axis; visible from beach and entrance
X=7.4;Z=4.8
s.box('stone',(X,.41,Z),(5.2,.65,5),True)
s.cylinder('stone',(X,.87,Z),2.15,2.15,.38,12,.85)
s.cylinder('ivory',(X,1.22,Z),1.72,1.72,.42,12,.92)
for i in range(12):
 a=i*math.tau/12
 s.sphere('shadow',(X+1.35*math.cos(a),1.43,Z+1.35*math.sin(a)),(.62,.61,.65),8,4)
rings=[]
for y,rx,rz in [(1.6,1.14,.8),(2.25,1.02,.72),(3.55,.72,.48),(4.45,.72,.42),(4.92,.56,.36)]:
 rings.append([(X+rx*math.cos(i*math.tau/14),y,Z+rz*math.sin(i*math.tau/14)) for i in range(14)])
s.ring('ivory',rings)
s.cylinder('ivory',(X,5.02,Z),.26,.24,.45)
s.sphere('ivory',(X,5.58,Z),(.9,1.03,.82),14,8)
s.sphere('shadow',(X,5.84,Z-.17),(1.02,.83,.83),14,7)
s.sphere('shadow',(X,6.31,Z-.18),(.53,.62,.52),12,6)
s.sphere('ivory',(X,5.53,Z+.40),(.13,.23,.12),8,4)
for side in [-1,1]:
 s.box('bronze',(X+side*.16,5.60,Z+.375),(.105,.028,.032),angle=side*6)
 s.tube('ivory',[(X+side*.52,4.62,Z),(X+side*.78,3.91,Z+.24),(X+side*.28,4.05,Z+.55)],[.31,.27,.20],10)
 s.sphere('ivory',(X+side*.17,4.14,Z+.61),(.29,.44,.22),10,6)
 s.tube('shadow',[(X+side*.34,4.65,Z+.31),(X+side*.28,3.42,Z+.49),(X+side*.55,2.08,Z+.59)],[.065,.055,.08],7)
# collider only for statue, not entire courtyard
s.boxes.append(dict(position=(X,3.7,Z),size=(2.0,4.2,1.7),yaw=0))
groups.append(s)
# Two serpentine dragons on low seawall-style bases; distinct heads, antlers, fins and paws.
for side in [-1,1]:
 d=Group('Naga_Kiri' if side<0 else 'Naga_Kanan','Patung Naga','Sepasang naga merupakan elemen ikonik kompleks Sanggar Agung. Model patung menggunakan bentuk badan melengkung, sisik, tanduk, dan kumis.')
 x=side*8.5;z=-.05
 d.box('stone',(x,.42,z),(5.3,.65,3.0),True)
 pts=[];rs=[]
 # tail at outer edge, head raised towards central courtyard
 for i in range(29):
  t=i/28
  pts.append((x+side*(2.2-4.1*t),1.10+.80*(math.sin(t*math.pi*2.35)**2)+1.40*t*t,z+.53*math.sin(t*math.pi*3)))
  rs.append(.12+.32*math.sin(t*math.pi*.80))
 d.tube('green',pts,rs,10)
 for i in range(4,26,3):
  p=pts[i];d.sphere('gold',(p[0],p[1]+rs[i],p[2]),(.24,.48,.25),7,4)
  for zz in [-1,1]:
   d.sphere('green2',(p[0],p[1],p[2]+zz*rs[i]*.82),(.27,.20,.13),8,4)
 h=pts[-1];h=add(h,(0,.19,0))
 d.sphere('green',h,(1.0,.89,.87),12,7)
 muzzle=add(h,(-side*.45,-.18,.07))
 d.sphere('green2',muzzle,(.92,.40,.75),10,5)
 d.sphere('gold',add(muzzle,(-side*.10,-.22,0)),(.74,.18,.54),10,4)
 for q in [-1,1]:
  eye=add(h,(-side*.12,.19,q*.40))
  d.sphere('ivory',eye,(.26,.23,.20),8,5)
  d.sphere('black',add(eye,(-side*.06,0,q*.08)),(.13,.13,.10),8,4)
  d.tube('gold',[add(h,(side*.22,.35,q*.26)),add(h,(side*.40,.79,q*.39)),add(h,(side*.68,.98,q*.48))],[.13,.085,.025],7)
  d.tube('gold',[add(muzzle,(-side*.24,0,q*.30)),add(muzzle,(-side*.65,.22,q*.58)),add(muzzle,(-side*.84,.52,q*.86))],[.043,.035,.014],6)
  d.tube('green2',[add(h,(side*.13,-.3,q*.29)),add(h,(side*.37,-.78,q*.57)),add(h,(side*.14,-1.04,q*.72))],[.20,.16,.14],8)
  d.sphere('gold',add(h,(side*.09,-1.04,q*.72)),(.52,.19,.33),8,4)
 d.boxes.append(dict(position=(h[0],h[1]-.35,h[2]),size=(1.0,1.7,1),yaw=0))
 groups.append(d)
write('SanggarAgung',groups)
print('Generated both landmarks.')

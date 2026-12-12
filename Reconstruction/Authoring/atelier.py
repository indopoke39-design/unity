"""Iron Sovereign atelier. Local joint coordinates, metres, +Y up, -Z forward.
Every section is drawn from profile rings or ruled panels. Clockwise face order for Godot.
The second UV channel encodes palette joint and surface. No borrowed geometry.
"""
from pathlib import Path
import math, struct, csv
from math import pi, sin, cos, sqrt
import numpy as np
from functools import lru_cache
steel=(0,'8c969e'); iron=(0,'464b52'); gold=(1,'c39650'); brass=(1,'986638')
coat=(2,'ffffff'); linen=(3,'bda984'); shade=(3,'292830')
mail=(4,'5e6267'); strap=(5,'513123'); boot=(5,'392720'); oak=(6,'88542f')
eye=(7,'211712');white=(7,'d9c0a3');cherry=(5,'672c23')
@lru_cache(None)
def rgb(c):return tuple(bytes.fromhex(c))
def start():
 global points,faces
 points=[];faces=[]
def add(b,m,p,u,v):
 points.append((*p,u,v,b,m[0],*rgb(m[1])))
def grid(b,m,rows,wrap=False,flip=False,us=1,vs=1):
 w=len(rows[0]);base=len(points)
 for j,row in enumerate(rows):
  for i,p in enumerate(row):
   add(b,m,p,i*us/(w-1),j*vs/(len(rows)-1))
   a=base+j*w+i
   if j and i:
    faces.extend([(a-w-1,a-1,a),(a-w-1,a,a-w)] if flip else [(a-w-1,a,a-1),(a-w-1,a-w,a)])
# ring order x=sin,z=-cos. Outward standard cross points -Z for up x tangent.
def ring(b,m,sections,n=16,x=0,z=0,fold=0,arc=pi,scale=1,shape=None):
 if lod==2 and len(sections)>=4:
  sections=[sections[0],sections[len(sections)//2],sections[-1]]
 n=max(4,int(n*(1,.49,.218)[lod]))
 rows=[]
 for j,sec in enumerate(sections):
  h,w,d=sec[:3];cx=x+(sec[3] if len(sec)>3 else 0);cz=z+(sec[4] if len(sec)>4 else 0)
  row=[]
  for i in range(n+1):
   a=arc*(2*i/n-1);f=1+fold*(sin(9*a+.45*j)+.5*sin(15*a-j*.2))
   p=(cx+sin(a)*w*f,h,cz-cos(a)*d*f)
   row.append(shape(p,a,j) if shape else p)
  rows.append(row)
 grid(b,m,rows,True,False,scale,scale)
def oval(b,m,c,r,n=12):
 x,h,z=c;w,y,d=r
 arcs=(-1.54,-1.09,-.55,0,.55,1.09,1.54) if not lod else (-1.49,-.4,.52,1.49)
 ring(b,m,[(h+y*sin(a),w*cos(a),d*cos(a)) for a in arcs],n,x,z)
def cord(b,m,p,q,r,s=None,n=7):
 d=np.subtract(q,p);length=np.linalg.norm(d);d=d/length
 t=np.cross(d,(0,0,1) if abs(d[2])<.9 else (1,0,0));t/=np.linalg.norm(t);k=np.cross(t,d)
 seg=max(3,n//(1+lod))
 vec=[t*cos(i*2*pi/seg)+k*sin(i*2*pi/seg) for i in range(seg+1)]
 grid(b,m,[[a+v*w for v in vec] for a,w in [(p,r),(q,r if s is None else s)]],vs=length*4)
def panel(b,m,p,q,r,s):grid(b,m,[[p,q],[s,r]])
def trim(b,m,y,w,d,t=.012,**kw):
 ring(b,m,[(y-t*.55,w-.003,d-.003),(y-t*.32,w,d),(y+t*.32,w,d),(y+t*.55,w-.003,d-.003)],**kw)
def face(f,k,leader):
 b=2
 skin=(7,['b87b5c','cf9572','b97c58','985c3b','ad7050'][f])
 hair=(5,['503529','995b31','302422','291d19','33201a'][f])
 jaw=[1,.91,1.04,.96,1.07][f]+.014*k
 def landmark(p,a,j):
  x,y,z=p
  socket=math.exp(-((abs(x)-.034)/.018)**2-((y-.111)/.014)**2)
  cheek=math.exp(-((abs(x)-.044)/.02)**2-((y-.087)/.019)**2)
  return x,y,z+(.011*socket-.006*cheek)*max(0,cos(a))
 profile=[(-.009,.031,.042,0,-.042),(.009,.05*jaw,.065,0,-.026),(.033,.066*jaw,.077,0,-.014),(.063,.071,.088,0,-.004),(.087,.078,.094),(.11,.077,.093),(.128,.079,.097),(.155,.081,.099),(.189,.073,.092),(.22,.052,.068),(.235,.01,.014)]
 ring(b,skin,profile if not lod else profile[::2],28,shape=landmark)
 if lod==0:
  ring(b,skin,[(.061,.009,.008),(.069,.017,.014,0,-.006),(.078,.014,.018,0,-.007),(.1,.009,.012),(.127,.008,.006)],12,z=-.092)
  for s in [-1,1]:
   oval(b,skin,(s*.078,.085,.004),(.015,.031,.015))
   oval(b,(7,'814b38'),(s*.085,.087,-.003),(.009,.02,.009))
   oval(b,white,(s*.033,.108,-.082),(.016,.006,.007))
   oval(b,eye,(s*.032,.108,-.089),(.005,.005,.002),8)
   cord(b,hair,(s*.012,.12,-.095),(s*.053,.127,-.078),.005,.002)
   cord(b,skin,(s*.016,.11,-.088),(s*.05,.113,-.081),.002)
   cord(b,(7,'824736'),(0,.041,-.095),(s*.023,.04,-.088),.0035,.002)
   cord(b,hair,(s*.073,.122,-.028),(s*.068,.045,-.035),.014,.009)
  oval(b,(7,'ab6350'),(0,.035,-.091),(.019,.004,.004))
 if (k!=1 and f!=1) or k==0:
  ring(b,hair,[(-.034-.01*f,.028,.027,0,-.06),(.005,.06,.057,0,-.038),(.029,.07,.072,0,-.017)],18,fold=.035)
  if lod==0:
   for s in [-1,1]:cord(b,hair,(0,.054,-.098),(s*.039,.033,-.083),.005,.009)
 # regional helmets, neck defence, cloth wraps, decorated brows and plumes
 accent=gold if leader or k==2 else steel
 if f==3:
  for j in range(4 if not lod else 2):
   y=.123+j*.025
   ring(b,linen if j!=1 else coat,[(y,.096,.12),(y+.023,.111,.124),(y+.046,.094,.115)],20,fold=.015,
    shape=lambda p,a,l:(p[0],p[1]+.018*sin(a+j*1.8),p[2]))
 elif f==1 or f==4:
  ring(b,iron if f==4 else steel,[(.128,.103,.119),(.164,.099,.113),(.226,.071,.08),(.29 if f==4 else .264,.009,.009)],20)
  trim(b,accent,.143,.107,.122,.021)
  if f==4:trim(b,boot,.132,.117,.131,.037,fold=.03)
  if not lod and f==1:cord(b,accent,(0,.146,-.122),(0,.067,-.117),.009,.006)
 else:
  ring(b,steel,[(.131,.102,.118),(.161,.103,.12),(.204,.094,.106),(.238,.069,.079),(.256,.034,.045),(.259,.002,.003)],24)
  trim(b,accent,.145,.107,.125,.019)
  if k==1:trim(b,iron,.136,.137,.15,.012)
  if k==2 and not f:
   ring(b,steel,[(.005,.079,.116),(.066,.1,.148),(.098,.107,.133)],20,arc=1.8)
   if not lod:
    for i in range(-4,5):cord(b,iron,(i*.013,.046,-.144+.003*abs(i)),(i*.013,.084,-.144+.003*abs(i)),.002)
 if k!=1 and lod<2:
  for s in [-1,1]:
   panel(b,iron if f!=2 else brass,(s*.081,.14,-.063),(s*.096,.127,.062),(s*.092,.019,.044),(s*.066,.005,-.069))
 if not lod and leader:
  for side in (-1,1):
   # Embossed temple plates and fluted cheek rims
   oval(b,brass,(side*.098,.137,-.009),(.012,.026,.023))
   oval(b,gold,(side*.108,.14,-.008),(.006,.012,.011))
   cord(b,brass,(side*.081,.138,-.064),(side*.066,.006,-.068),.004,.007)
  if f in (1,4):
   for side in [-1,1]:
    for j in range(7):
     oval(b,hair,(side*(.081+.005*sin(2*j)),.079-j*.029,.048),(.021,.022,.02))
    trim(b,gold,-.085,.024,.024,.013,x=side*.081,z=.048,n=9)
 if leader or (f==2 and k==0):
  if f==0:
   for i in range(8 if lod<2 else 4):
    a=i*pi/4
    cord(b,gold,(.1*sin(a),.149,.119*cos(a)),(.093*sin(a),.198,.11*cos(a)),.013,.002)
  for i in range(-2,3) if not lod else [0]:
   ring(b,coat if f!=2 else cherry,[(.248,.015,.024),(.315,.027,.072,0,.023),(.353,.033,.102,0,.074),(.372,.013,.064,0,.118)],10,x=.011*i,fold=.07)
def human(number):
 f,k=divmod(number,4);lead=k==3;heavy=k==2 or lead or number in (0,5,8,9)
 piping=gold if lead else brass if heavy else strap
 w=[1,.99,1.06,.95,1.02][f]*(1.06 if heavy else .96)
 ring(0,mail if heavy else coat,[(-.27,.225*w,.167),(-.12,.202*w,.148),(.07,.166*w,.119)],20,fold=.034,scale=2)
 ring(1,coat,[(-.067,.184*w,.124),(.07,.17*w,.118),(.29,.224*w,.143),(.41,.225*w,.135),(.481,.125,.097)],24,fold=.018,scale=2)
 ring(1,mail,[(.4,.119,.099),(.56,.083,.082),(.63,.072,.073)],18)
 if heavy:
  ring(1,steel if f in (0,2) else iron,[(.06,.175*w,.129),(.145,.192*w,.138),(.31,.235*w,.168,0,-.009),(.395,.217*w,.153),(.454,.15,.11)],24,shape=lambda p,a,j:(p[0],p[1]-.022*cos(a*2),p[2]-.018*max(0,cos(a))**12))
  if f in (2,3,4) and lod<2:
   for j in range(5):
    y=.099+.047*j;x=(.187+.012*j)*w
    ring(1,brass if f==4 else steel,[(y,x+.01,.158+j*.009),(y+.009,x+.013,.16+j*.009),(y+.051,x,.15+j*.009)],16)
  if lod<2:
   for s in [-1,1]:
    cord(1,piping,(s*.142,.426,-.12),(s*.02,.29,-.207),.009)
    cord(1,piping,(s*.02,.29,-.207),(s*.064,.09,-.136),.007)
  trim(1,piping,.461,.15,.12,.021)
 if lod<2:
  trim(0,piping,-.245,.229*w,.172,.024,fold=.02)
  ring(1,boot,[(.001,.19*w,.133),(.066,.185*w,.133)],22)
  if not lod:
   trim(1,brass,.066,.186*w,.134,.007)
   for i in range(14):
    a=pi*i/7;oval(1,gold,(.191*w*sin(a),.033,.134*cos(a)),(.006,.006,.006),6)
   for y in [.01,.057]:cord(1,gold,(-.038,y,-.143),(.038,y,-.143),.006)
   for x in [-.037,.037]:cord(1,gold,(x,.01,-.143),(x,.057,-.143),.005)
  if not heavy or f==1:
   for s in [-1,1]:
    cord(1,strap,(s*.15,.436,-.113),(0,.256,-.158),.023)
    cord(1,strap,(0,.256,-.158),(-s*.118,.057,-.11),.022)
 if lead or f in (0,2,3) and k!=1:
  for j in range(2 if lod<2 else 1):
   length=.48 if lod<2 else .96
   rows=[]
   for l in range(6 if not lod else 3):
    t=l/(5 if not lod else 2);v=(j+t)*length
    rows.append([((i/6-1)*(.19+.133*v),-t*length,.024*sin(i*2+v)+.085*t) for i in range(0,13,3 if lod==2 else 1)])
   grid(15 if not j else 32,coat,rows,us=2,vs=2)
   if not j and not lod and lead:
    for side in (-1,1):
     cord(15,brass,(side*.179,0,.024),(side*.247,-.465,.127),.005)
    for v in [0,.019]:
     cord(15,gold,(0,-.244+v,.064),(.072,-.162+v,.052),.007)
     cord(15,gold,(0,-.244+v,.064),(-.072,-.162+v,.052),.007)
   if j and not lod:
    grid(32,gold if lead else linen,[[(x,y+.043,z+.003) for x,y,z in rows[-1]],[(x,y+.025,z+.004) for x,y,z in rows[-1]]])
 if number in (1,9,10,13,17) and lod<2:
  cord(1,strap,(.137,-.06,.139),(.228,.455,.185),.06,.069)
  for i in range(5):cord(1,linen,(.191+i*.014,.36,.18),(.225+i*.013,.58+i%2*.032,.18),.006)
 face(f,k,lead)
 for i,s in enumerate((1,-1)):
  a=3+3*i;l=9+3*i
  ring(a,mail if heavy else coat,[(-.34,.06,.063),(-.2,.074,.079),(-.08,.089,.087),(.025,.077,.079),(.077,.025,.03)],14,fold=.03)
  if heavy or f==4:
   ring(a,steel if f!=4 else strap,[(-.13,.105,.11),(-.065,.114,.123),(.026,.105,.112),(.079,.071,.084),(.094,.01,.01)],18)
   if lod<2:
    for j in range(2 if heavy else 1):trim(a,piping,-.119-j*.044,.109-j*.012,.117-j*.012,.018)
  ring(a+1,steel if heavy and f in (0,2) else strap,[(-.29,.046,.047),(-.185,.059,.065),(-.06,.073,.074),(.033,.058,.061)],14)
  if lod<2:
   for y,r in [(-.266,.052),(-.065,.078)]:trim(a+1,piping,y,r,r,.016,n=12)
  if lod<2:oval(a+2,boot,(0,0,0),(.054,.069,.071))
  else:cord(a+2,boot,(0,.059,0),(0,-.063,0),.059,n=4)
  if not lod:
   for j in range(4):
    y=.044-j*.027;cord(a+2,iron if heavy else strap,(-.043,y,-.047),(.043,y,-.047),.017,.014)
   cord(a+2,strap,(-s*.049,.055,-.01),(-s*.042,.008,-.067),.02)
   oval(a+2,strap,(-s*.049,.055,-.01),(.02,.02,.021),8)
   oval(a+2,strap,(-s*.042,.008,-.067),(.02,.021,.019),8)
   for j in range(4):
    for tip in (-1,1):oval(a+2,iron if heavy else strap,(tip*.043,.044-j*.027,-.047),(.014,.014,.014),6)
  ring(l,shade,[(-.445,.077,.077),(-.23,.088,.1),(-.035,.104,.123),(.06,.088,.09)],14,fold=.016)
  ring(l+1,boot,[(-.416,.061,.068),(-.32,.058,.073),(-.16,.082,.094,0,.014),(.01,.074,.079)],14)
  if heavy and lod<2:
   ring(l+1,steel,[(-.33,.064,.079),(-.132,.091,.098),(-.03,.084,.092)],14,arc=1.8)
   oval(l+1,iron,(0,-.011,-.049),(.083,.076,.062))
  if lod<2:
   trim(l+1,strap,-.08,.089,.098,.024,n=12)
   trim(l+1,brass,-.328,.068,.083,.013,n=12)
  ring(l+2,boot,[(-.087,.078,.153,0,-.074),(-.057,.079,.158,0,-.075),(-.003,.072,.136,0,-.055),(.056,.062,.072)],14)
  if not lod:trim(l+2,eye,-.079,.081,.16,.022,z=-.075)

def mount():
 hide=(8,'69402e'); mane=(5,'291d1a');b=21
 # longitudinal stations from croup to chest
 rows=[]
 for z,y,w,h in [(.86,1.18,.045,.08),(.76,1.13,.244,.302),(.57,1.1,.318,.378),(.29,1.09,.304,.34),(.02,1.04,.322,.355),(-.28,1.049,.349,.392),(-.534,1.105,.312,.395),(-.674,1.12,.247,.297),(-.736,1.15,.113,.208)]:
  n=[24,12,6][lod]
  rows.append([(sin(i*2*pi/n)*w,y-cos(i*2*pi/n)*h,z) for i in range(n+1)])
 grid(b,hide,rows,us=3,vs=3,flip=True)
 # head bone pivots at withers
 ring(22,hide,[(-.19,.223,.24),(.06,.25,.33,0,-.014),(.302,.176,.247,0,-.159),(.476,.135,.171,0,-.28),(.574,.082,.12,0,-.323)],20)
 ring(22,hide,[(.137,.059,.063,0,-.637),(.19,.094,.112,0,-.618),(.252,.095,.127,0,-.577),(.351,.109,.153,0,-.49),(.469,.139,.172,0,-.428),(.578,.129,.132,0,-.4),(.633,.077,.095,0,-.375)],20)
 ring(22,mane,[(.02,.062,.107,0,.248),(.18,.063,.102,0,.136),(.406,.068,.086,0,-.048),(.669,.04,.1,0,-.284)],12,fold=.075)
 ring(23,mane,[(-.944,.028,.039,0,.26),(-.761,.081,.072,0,.223),(-.34,.068,.074,0,.127),(.02,.053,.057)],14,fold=.1)
 for s in [-1,1]:
  cord(22,hide,(s*.071,.574,-.337),(s*.108,.748,-.378),.047,.004)
  if not lod:
   cord(22,mane,(s*.08,.609,-.387),(s*.107,.716,-.384),.021,.003)
   cord(22,hide,(s*.126,.49,-.468),(s*.096,.46,-.548),.019,.011)
   for z in [-.179,.18]:
    cord(21,brass,(s*.315,1.22,z),(s*.312,.931,z),.013)
   for z in [-.21,-.12,-.03,.06,.15,.24,.33]:
    oval(21,brass,(s*.35,1.074,z),(.009,.009,.009),6)
   for d in range(5):
    cord(23,mane,(s*.031,-.068,.025),(s*(.034+d*.011),-.714-d*.041,.218+d*.015),.018,.008)
  if lod<2:
   oval(22,eye,(s*.123,.467,-.497),(.023,.026,.028))
   oval(22,mane,(s*.067,.203,-.686),(.022,.021,.032))
   cord(22,boot,(s*.112,.58,-.349),(s*.097,.247,-.586),.019)
   cord(22,strap,(s*.097,.235,-.59),(s*.184,.109,.198),.009)
   cord(21,boot,(s*.184,1.39,-.26),(s*.21,1.76,-.36),.011)
   oval(22,gold,(s*.111,.259,-.593),(.014,.026,.027))
   for y,z,r in [(.253,-.574,.101),(.536,-.411,.144)]:trim(22,boot,y,r,r+.033,.033,z=z)
   cord(21,boot,(s*.269,1.392,0),(s*.399,.765,-.226),.025)
   cord(21,steel,(s*.399,.765,-.23),(s*.399,.765,-.052),.016)
   for z in (-.15,.19):cord(21,strap,(s*.31,1.156,z),(s*.295,.86,z),.029)
 # blanket follows the barrel, leather seat, raised cantle
 grid(b,coat,[[(.345*sin(a),1.108+.352*cos(a),z) for a in np.linspace(-2.04,2.04,17)] for z in [-.316,.014,.43]],us=3,vs=2)
 ring(b,boot,[(1.346,.265,.384),(1.46,.247,.354),(1.511,.157,.287)],18)
 oval(b,strap,(0,1.5,.23),(.235,.115,.108))
 for i in range(4):
  l=24+i*2;back=i>=2
  ring(l,hide,[(-.613,.061,.072,0,.06 if back else 0),(-.389,.081,.109,0,-.082 if back else .039),(-.203,.114,.157),(.031,.15,.206),(.186,.095,.096)],14)
  ring(l+1,hide,[(-.522,.048,.063),(-.43,.054,.064,0,.024),(-.237,.041,.049,0,.022),(-.055,.065,.081),(.063,.059,.072)],12)
  ring(l+1,eye,[(-.596,.072,.095,0,-.031),(-.575,.071,.093,0,-.03),(-.491,.054,.064)],12)
def gear(k):
 b=16
 if k in (0,5):
  # diamond cross section and fuller
  length=1.04 if k==0 else 1.37
  for s in [-1,1]:
   grid(b,steel,[[(u*w,y,s*z) for u,z in [(-1,0),(-.73,.007),(0,.012),(.73,.007),(1,0)]] for y,w in [(.102,.042),(.27,.039),(length-.152,.023),(length,.001)]],flip=s==1)
   cord(b,brass,(0,.101,0),(s*(.168 if k==0 else .227),.077,0),.021,.013)
  end=-.135 if k==0 else -.299
  cord(b,boot,(0,end,0),(0,.104,0),.019)
  oval(b,gold,(0,end,0),(.037,.041,.034))
  if not lod:
   for j in range(8):trim(b,brass,end+.026*j,.02,.02,.006,n=8)
 elif k in (1,2):
  cord(b,oak,(0,-.18,0),(0,.764,0),.021,.028)
  if k==1:
   for s in [-1,1]:
    grid(b,iron,[[(-.061,y,s*.031),(.048,y,s*.034),(w,y,s*.003)] for y,w in [(.54,.23),(.623,.259),(.717,.244),(.804,.196)]],flip=s==1)
   cord(b,steel,(.231,.54,0),(.258,.625,0),.01)
   cord(b,steel,(.258,.625,0),(.197,.807,0),.009)
  else:
   for i in range(7):
    a=i*2*pi/7
    ring(b,steel,[(.557,.019,.025),(.64,.047,.044,.041*cos(a),.041*sin(a)),(.72,.049,.044,.054*cos(a),.054*sin(a)),(.79,.01,.01)],8)
  for y in (-.12,.156,.545,.784):trim(b,brass,y,.032,.032,.025,n=10)
 elif k in (3,4,8,11,12,13):
  end,hi,w,tip={3:(-.61,1.56,.019,.261),4:(-.874,1.99,.028,.35),8:(-.68,.852,.015,.168),11:(-.57,.134,.006,.074),12:(-.31,.102,.008,.062),13:(-.68,.852,.015,.168)}[k]
  if k>=11:b=18
  cord(b,oak,(0,end,0),(0,hi,0),w*1.15,w*.84)
  ring(b,steel,[(hi-.04,w*1.16,w*1.16),(hi,w,w),(hi+tip*.36,w*(2.4 if k==3 else 1.48),w*.82),(hi+tip,.001,.001)],8)
  if k==4:ring(b,coat,[(-.47,.04,.04),(-.07,.036,.036),(.104,.093,.093),(.124,.03,.03),(.63,.026,.026)],12)
  if k in (11,12):
   for s in [-1,1]:panel(b,linen,(0,end,0),(s*.028,end,0),(s*.017,end+.076,0),(0,end+.12,0))
  if k in (3,4):trim(b,brass,hi-.035,w*1.29,w*1.29,.036)
 elif k in (6,7):
  bow=k==6
  if not bow:
   cord(b,oak,(0,0,.28),(0,0,-.55),.044,.026)
   cord(b,steel,(0,.036,.15),(0,.036,-.564),.012)
  for s in [-1,1]:
   v=[(0,0,0),(0,.31*s,.012),(0,.576*s,.151),(0,.76*s,.197),(0,.818*s,.157)] if bow else [(0,0,-.484),(.267*s,0,-.424),(.421*s,0,-.326)]
   for j,(p,q) in enumerate(zip(v,v[1:])):cord(b,oak if bow else iron,p,q,.023-j*.004,.018-j*.004)
   # String shafts are stretched by their own bones
   cord(19 if s==1 else 20,linen,(0,0,0),(0,1,0),.0022)
 elif k in (9,10):
  b=17
  for side in ([1] if lod==2 else [1,-1]):
   def shield(a,r):
    x=sin(a)*.394;y=cos(a)*.394
    if k==9:
     x*=.89+.17*cos(a);y=(.398 if cos(a)>0 else .541)*cos(a)
    return (x*r,y*r,-.078*(1-r*r)-.022*side)
   for ri,ro,m in ([(.001,1,coat)] if lod==2 else [(0.001,.89,coat),(.89,.947,gold),(.947,1,iron)]):
    grid(b,m,[[shield(a,r) for a in np.linspace(-pi,pi,33 if lod<2 else 13)] for r in [ri,ro]],flip=side<0)
  if lod==2:return
  oval(b,iron,(0,0,-.097),(.112,.112,.066))
  oval(b,brass,(0,0,-.138),(.069,.069,.033))
  if lod<2:
   for i in range(12 if k==10 else 4):
    a=i*pi/(6 if k==10 else 2)
    def inlay(angle,r):
     x,y,z=shield(angle,r);return (x,y,z-.047)
    panel(b,linen,inlay(a-.31,.227),inlay(a-.081,.618),inlay(a,.83),inlay(a+.31,.227))
    if not lod:
     x,y,z=shield(a,.964)
     oval(b,brass,(x,y,z-.037),(.013,.013,.012),7)
   cord(b,strap,(-.139,0,.036),(.139,0,.036),.019)
def write(n):
 p=np.array(points,float);f=np.array(faces,np.int32)
 xyz=p[:,:3];a,b,c=xyz[f].transpose(1,0,2)
 raw=np.cross(c-a,b-a);length=np.linalg.norm(raw,axis=1)
 f=f[length>1e-11];raw=raw[length>1e-11]
 normals=np.zeros_like(xyz)
 for j in range(3):np.add.at(normals,f[:,j],raw)
 # Join coincident UV seams belonging to the same rigid part and material.
 keys=np.c_[np.round(xyz,6),p[:,5:]]
 _,group=np.unique(keys,axis=0,return_inverse=True)
 group=group.ravel();acc=np.zeros_like(normals);np.add.at(acc,group,normals);normals=acc[group]
 lengths=np.linalg.norm(normals,axis=1)
 valid=lengths>1e-12
 if not valid.all():
  f=f[np.all(valid[f],axis=1)]
  remap=np.cumsum(valid)-1;f=remap[f];p=p[valid];normals=normals[valid];lengths=lengths[valid]
 normals/=lengths[:,None]
 assert len(f)>0 and len(p)<65536 and f.max()<len(p) and np.isfinite(p).all() and np.max(p[:,5])<=32
 assert np.min(np.linalg.norm(normals,axis=1))>.99
 buf=np.zeros(len(p),dtype=[('geo','<f4',8),('attrs','u1',5)])
 buf['geo']=np.c_[p[:,:3],normals,p[:,3:5]];buf['attrs']=p[:,5:]
 dest.write(struct.pack('<III',n,len(p),len(f)));dest.write(buf.tobytes());dest.write(f.astype('<u2').tobytes())
 audit.writerow([lod,n%100,len(p),len(f),len(np.unique(p[:,5]))])
Path('out').mkdir(exist_ok=True)
with open('Phone/Art/Host.bin','wb') as dest,open('out/meshes.csv','w') as report:
 audit=csv.writer(report);audit.writerow(['lod','asset','vertices','triangles','joints'])
 dest.write(b'ISH6')
 for lod in range(3):
  for i in range(35):
   start()
   if i<20:human(i)
   elif i==20:mount()
   else:gear(i-21)
   write(lod*100+i)
print('PASS generated 35 assets x 3 levels')

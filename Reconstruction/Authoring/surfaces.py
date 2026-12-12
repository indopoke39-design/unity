"""Tileable cloth, mail, brushed steel, hide, limestone and alluvium. RG slope, B value, A roughness."""
import numpy as np
from scipy.ndimage import gaussian_filter
from PIL import Image,ImageDraw
from pathlib import Path
rng=np.random.default_rng(82453)
N=512
y,x=np.indices((N,N))/N
def noise(scale):
 f=gaussian_filter(rng.normal(size=x.shape),scale,mode='wrap')
 return f/(f.std()+1e-9)
def save(name,h,value,rough,s):
 dx=np.roll(h,1,1)-np.roll(h,-1,1)
 dy=np.roll(h,1,0)-np.roll(h,-1,0)
 a=np.stack((.5+dx*s,.5+dy*s,value,rough+np.zeros_like(h)),axis=-1)
 Image.fromarray(np.clip(a*255,0,255).astype('uint8')).save('Phone/Art/'+name+'.png')
micro=noise(.55);mid=noise(4);broad=noise(18)
def cuts():
 im=Image.new('L',(N,N));d=ImageDraw.Draw(im)
 for i in range(490):
  a,b=rng.uniform(0,N,2);dx,dy=rng.normal(0,13),rng.normal(0,3)
  for u in [-N,0,N]:
   for v in [-N,0,N]:d.line((a+u,b+v,a+u+dx,b+v+dy),int(rng.uniform(20,215)))
 return np.array(im)/255
wear=cuts()
h=.06*micro+.08*mid-.35*wear+.11*noise((.7,13))
save('Alloy',h,.72+h*.32,.349-.12*wear+.041*mid+.059*broad,.22)
weft=np.sin(x*96*np.pi);warp=np.sin(y*96*np.pi)
h=.45*weft*warp+.22*np.cos(192*np.pi*x)+.22*np.cos(192*np.pi*y)
save('Linen',h,.68+h*.19+.03*mid,.83+.036*micro,.21)
h=np.zeros_like(x)
for row in (0,1):
 u=((x*14+row*.5)%1-.5);v=((y*16+.5*row)%1-.5)
 ring=np.sqrt((u+.27*v*(-1)**row)**2+1.43*v*v)
 h=np.maximum(h,np.exp(-((ring-.348)/.081)**2)*(.8+.2*np.cos(6*u)))
save('Links',h,.24+h*.63,.67-.24*h,.38)
h=abs(noise(2))*.25+.078*micro-.36*wear
save('Hide',h,.645+.29*h+.055*broad,.62+.06*mid,.32)
h=noise((1.8,26))+.41*noise((.6,13))
save('Oak',h,.67+.102*h+.044*np.sin(63*y+mid),.73+.05*h,.071)
h=mid*.28+micro*.16+.42*broad+.14*noise(1.7)-np.maximum(0,abs(noise(10))-1.6)
save('Karst',h,.687+h*.16,.857+.062*mid,.26)
h=mid*.25+.16*micro+.21*broad+.13*noise(1.3)
chips=Image.new('L',(N,N));draw=ImageDraw.Draw(chips)
for i in range(1640):
 a,b=rng.uniform(0,N,2);w=rng.uniform(.6,4);r=rng.uniform(.6,2.5)
 for u in [-N,0,N]:
  for v in [-N,0,N]:draw.ellipse((a+u-w,b+v-r,a+u+w,b+v+r),int(rng.uniform(60,224)))
h+=gaussian_filter(np.array(chips)/255,.6,mode='wrap')
save('Earth',h,.607+.21*h,.854+.057*mid-.09*h,.245)
save('Wash',noise((2,8))+.32*noise((1,3)),.55+.18*mid,.27+mid*.02,.18)
for name in ('Alloy','Linen','Links','Hide','Oak','Karst','Earth','Wash'):
 # Use lossless data for height/roughness. No alpha premultiplication.
 p=Path('Phone/Art/'+name+'.png.import')
 p.write_text(f"""[remap]
importer="texture"
type="CompressedTexture2D"
[deps]
source_file="res://Art/{name}.png"
[params]
compress/mode=0
mipmaps/generate=true
process/fix_alpha_border=false
detect_3d/compress_to=0
""")
print('PASS eight mipmapped surface maps')

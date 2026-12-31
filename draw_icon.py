import numpy as np, struct,io
from PIL import Image
from pathlib import Path
# Regenerate only in this script directory.
import os
os.chdir(Path(__file__).resolve().parent)
sizes=[16,20,24,28,32,36,40,42,44,48,60,64,72,80,96,128,256]
def icon(n):
 S=8 if n<96 else 4
 y,x=np.mgrid[:n*S,:n*S].astype(float)
 x=(x+.5)*256/(n*S)-128;y=(y+.5)*256/(n*S)
 out=np.zeros((*x.shape,4))
 def over(col,a):
  a=np.clip(a,0,1)[...,None]
  out[:,:,:3]=np.asarray(col)*a+out[:,:,:3]*(1-a)
  out[:,:,3:]=a+out[:,:,3:]*(1-a)
 small=n<=24
 for j,(cx,cy,a,b) in enumerate([(7,168,(35,106,237),(93,34,214)),(0,128,(32,202,249),(61,69,250)),(-7,88,(88,255,249),(5,123,246))]):
  X=x-cx;Y=y-cy
  u=np.abs((X+Y*1.72)/1.4142)-83+22
  v=np.abs((X-Y*1.72)/1.4142)-83+22
  d=np.hypot(np.maximum(u,0),np.maximum(v,0))+np.minimum(np.maximum(u,v),0)-22
  t=np.clip(.45+X/340+Y/145,0,1)[...,None]
  col=a*(1-t)+b*t
  col+=np.exp(-((X+48+Y*.64)/46)**2)[...,None]*[13,14,9]
  if j>0:over([19,25,158],(d>=0)*np.exp(-np.maximum(d,0)/9)*.58*(out[:,:,3]>.3))
  over(col,(d<0)*(.95 if j==0 else .78))
  stroke=6 if small else 3.2 if n<=48 else 2
  over([211,253,255],(d<0)*(d>-stroke)*np.clip(.62-Y/210,.28,.94))
  over([255,255,255],(d<-stroke)*(d>-stroke-4)*np.maximum(0,-Y/200))
 out[:,:,:3]/=np.maximum(out[:,:,3:],.0001)
 return Image.fromarray(np.uint8(np.clip(out,0,255)*[1,1,1,255])).resize((n,n),Image.Resampling.LANCZOS)
imgs={i:icon(i) for i in sizes}
chunks=[]; entries=b'';off=6+16*len(sizes)
for n,img in imgs.items():
 if n>=96:
  data=io.BytesIO();img.save(data,'PNG');blob=data.getvalue()
 else:
  rgba=np.array(img)[::-1]
  mask=np.packbits(np.pad(rgba[:,:,3]==0,((0,0),(0,(-n)%32))),axis=1).tobytes()
  blob=struct.pack('<IiiHHIIiiII',40,n,2*n,1,32,0,n*n*4,0,0,0,0)+rgba[:,:,[2,1,0,3]].tobytes()+mask
 entries+=struct.pack('<BBBBHHII',n%256,n%256,0,0,1,32,len(blob),off);chunks.append(blob);off+=len(blob)
Path('app.ico').write_bytes(struct.pack('<HHH',0,1,len(sizes))+entries+b''.join(chunks))
imgs[96].save('mark.png')


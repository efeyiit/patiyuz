# Yeşil perdedeki koşan iskeletten dönen 16 karelik koşu şeridi çıkarır. Kullanım: hazirla_iskelet.py <kare klasörü> <çıktı png> <kontrol png>
import sys,pathlib,numpy as np
from PIL import Image,ImageFilter,ImageDraw
K=[]
for p in sorted(pathlib.Path(sys.argv[1]).glob("*.png")):
    a=np.asarray(Image.open(p).convert("RGB")).astype(np.float32); r,g,b=a[...,0],a[...,1],a[...,2]; m=np.maximum(r,b)
    al=np.clip((1-(g-m)/np.maximum(g,1)-0.22)/0.45,0,1); al[np.maximum(g,m)<8]=0   # gölge koyu ama saf yeşil olduğu için kendiliğinden düşer
    al[:10]=0; al[-10:]=0; al[:,:10]=0; al[:,-10:]=0; ys,xs=np.where(al>.6)
    if len(ys)<500: continue
    x0,x1,y0,y1=xs.min(),xs.max(),np.percentile(ys,.05),np.percentile(ys,99.95)
    if x0<=12 or x1>=1907: continue
    ust=ys<y0+(y1-y0)*.42; K.append((np.dstack([r,np.minimum(g,m),b,al*255]).astype(np.uint8),xs[ust].mean(),y0,y1))
n=len(K); t=np.arange(n); print("tam gorunen kare",n)
cx=np.polyval(np.polyfit(t,[k[1] for k in K],2),t); al=np.polyval(np.polyfit(t,[k[3] for k in K],1),t); us=np.polyval(np.polyfit(t,[k[2] for k in K],1),t)
W,H=560,600; N=[]
for i,k in enumerate(K):
    s=(al[i]-us[i])/540; N.append(Image.fromarray(k[0]).transform((W,H),Image.AFFINE,(s,0,cx[i]-W/2*s,0,s,al[i]-570*s),Image.BICUBIC))
kc=[np.asarray(i.resize((140,150)))[...,3].astype(np.float32) for i in N]
en=min(((sum(np.abs(kc[a+d]-kc[a]).mean() for d in [0]) if False else np.abs(kc[a+L]-kc[a]).mean()),a,L) for L in range(26,40) for a in range(0,n-L)); f,a,L=en; print("dongu fark=%.1f bas=%d uzunluk=%d"%en)
S=Image.new("RGBA",(W*16,H),(0,0,0,0)); Z=Image.new("RGB",(W*16//4,H//4*2+0),(60,50,90)); O=[]
for j in range(16):
    i=N[int(round(a+j*L/16))]; m=i.getchannel("A"); d=m.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1.6)); z=Image.new("RGBA",(W,H),(16,12,28,0)); z.putalpha(d.point(lambda v:int(v*.8))); z.alpha_composite(i); S.paste(z,(j*W,0)); O.append(z)
S.save(sys.argv[2],optimize=True); C=Image.new("RGB",(280*8,300*2),(70,60,100)); D=ImageDraw.Draw(C)
for j,z in enumerate(O): q=z.resize((280,300)); C.paste(q,(j%8*280,j//8*300),q); D.text((j%8*280+4,j//8*300+2),str(j),fill="yellow",font_size=26)
C.save(sys.argv[3])

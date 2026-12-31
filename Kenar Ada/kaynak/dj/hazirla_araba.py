# Camaro'nun bir donut turunu yeşil perdeden keser (48 kare, 8x6 ızgara). Kullanım: hazirla_araba.py <kareler> <çıktı> <kontrol>
import sys,pathlib,numpy as np
from PIL import Image,ImageFilter,ImageDraw
F=[np.asarray(Image.open(p).convert("RGB")).astype(np.float32) for p in sorted(pathlib.Path(sys.argv[1]).glob("*.png"))]
bg=np.median(np.stack([f[:12].reshape(-1,3) for f in F[::10]]).reshape(-1,3),0); ebg=bg[1]-max(bg[0],bg[2]); print("zemin",bg,len(F))
def kes(f):
    ex=f[...,1]-np.maximum(f[...,0],f[...,2]); a=np.clip(1-ex/ebg,0,1); a=np.where(a<.07,0,a); c=(f-(1-a[...,None])*bg)/np.maximum(a[...,None],.07); c=np.clip(c,0,255); c[...,1]=np.minimum(c[...,1],np.maximum(c[...,0],c[...,2])); return c,a
kc=[np.asarray(Image.fromarray((kes(f)[1]*255).astype(np.uint8)).resize((180,68))).astype(np.float32) for f in F]
kc=[np.where(x>225,255,0) for x in kc]
f,a,L=min((np.abs(kc[a+L]-kc[a]).mean(),a,L) for L in range(78,104) for a in range(0,len(F)-L)); print("dongu fark=%.1f bas=%d uzunluk=%d kare"%(f,a,L))
W,H=900,340; S=Image.new("RGBA",(W*8,H*6)); 
for j in range(48):
    c,al=kes(F[int(round(a+j*L/48))]); g=c.mean(-1); m=Image.fromarray((al*255).astype(np.uint8)); govde=m.point(lambda v:255 if v>236 else 0).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MaxFilter(5))
    ds=np.asarray(govde.filter(ImageFilter.MaxFilter(5)))>0; duman=(~ds)&(g>45); c[duman]=(np.clip(g[duman]*0.55+118,0,232)[:,None]*np.array([1.0,.985,.97])); al2=np.where(duman,np.clip(al*1.25,0,.9),al); c[ds]=np.clip(c[ds]*1.35+6,0,255)
    # Duman tek renktir, biçimini yumuşatılmış saydamlık verir: videonun sıkıştırma kareleri görünmez.
    da=np.where(duman,al2,0); da[ds]=np.where(al[ds]>.5,.6,0); da=np.asarray(Image.fromarray((da*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5))); yer=(~duman)&(al2>.08)&~ds
    z0=Image.new("RGBA",(W,H),(204,201,198,0)); z0.putalpha(Image.fromarray(da)); go=Image.new("RGBA",(W,H),(8,8,12,0)); go.putalpha(Image.fromarray((np.where(yer,al2,0)*150).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.5))); dis=govde.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(1)); z=Image.new("RGBA",(W,H)); z.alpha_composite(z0); z.alpha_composite(go)
    k=Image.new("RGBA",(W,H),(247,243,234,0)); k.putalpha(dis); z.alpha_composite(k); us=Image.fromarray(c.astype(np.uint8)).convert("RGBA"); us.putalpha(govde.filter(ImageFilter.GaussianBlur(1.1))); z.alpha_composite(us); S.paste(z,(j%8*W,j//8*H))
S.save(sys.argv[2],compress_level=9)
C=Image.new("RGB",(450*4,170*3),(60,40,80)); T=Image.open(sys.argv[2]).convert("RGBA")
for n,j in enumerate(range(0,48,4)): q=T.crop((j%8*W,j//8*H,j%8*W+W,j//8*H+H)).resize((450,170)); C.paste(q,(n%4*450,n//4*170),q)
C.save(sys.argv[3])

# Dans eden yavru kediyi yeşil perdeden keser, 32 karelik döngü yapar (8x4). Kullanım: hazirla_dalgic.py <kareler> <çıktı> <kontrol>
import sys,pathlib,numpy as np
from PIL import Image,ImageFilter,ImageDraw
F=[np.asarray(Image.open(p).convert("RGB")).astype(np.float32) for p in sorted(pathlib.Path(sys.argv[1]).glob("*.png"))]; N=len(F)
def alfa(f): return np.clip((170-(f[...,1]-np.maximum(f[...,0],f[...,2])))/110,0,1)
A=[alfa(f) for f in F]; ust=np.array([np.where(a.max(1)>.5)[0].min() for a in A]); sol=np.array([np.where(a.max(0)>.5)[0][[0,-1]] for a in A]); alt=np.array([np.where(a.max(1)>.5)[0].max() for a in A]); print("kare",N,"ust",ust.min(),ust.max(),"alt",alt.max(),"x",sol.min(),sol.max())
x=ust-np.convolve(ust,np.ones(31)/31,"same"); x=x[16:-16]; ac=[float((x[:-L]*x[L:]).mean()/x.var()) for L in range(5,40)]; print("ziplama periyodu adaylari",sorted([(round(c,2),L+5) for L,c in enumerate(ac)],reverse=True)[:6])
G=[np.asarray(Image.fromarray(f.astype(np.uint8)).resize((90,110))).astype(np.float32) for f in F]
R=sorted((float(np.abs(G[a+L]-G[a]).mean()+np.abs(G[a+L-1]-G[a-1]).mean()),a,L) for L in range(24,100) for a in range(1,N-L)); print("dongu adaylari",[(round(f,2),a,L) for f,a,L in R[:8]]); _,a,L=R[0]
W,H=360,440; S=Image.new("RGBA",(W*8,H*4)); K=32
for j in range(K):
    i=int(round(a+j*L/K)); f=F[i].copy(); al=A[i]; f[...,1]=np.minimum(f[...,1],np.maximum(f[...,0],f[...,2])); m=Image.fromarray((al*255).astype(np.uint8)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(.7)); d=m.filter(ImageFilter.MaxFilter(13)).filter(ImageFilter.GaussianBlur(1.2))
    z=Image.new("RGBA",(W,H),(247,243,234,0)); z.putalpha(d); u=Image.fromarray(np.clip(f*1.08,0,255).astype(np.uint8)).convert("RGBA"); u.putalpha(m); z.alpha_composite(u); S.paste(z,(j%8*W,j//8*H))
S.save(sys.argv[2],compress_level=9); C=Image.new("RGB",(180*8,220*4),(60,40,80)); q=S.resize(C.size); C.paste(q,(0,0),q); C.save(sys.argv[3])
yy=np.array([ust[int(round(a+j*L/K))] for j in range(K)]); print("dongu bas",a,"uzunluk",L,"kafa yuksekligi",yy.tolist())

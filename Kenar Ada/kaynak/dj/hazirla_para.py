# Para videosundan tek duran banknotları keser (4 adet, yan yana). Kullanım: hazirla_para.py <kareler> <çıktı> <kontrol>
import sys,pathlib,numpy as np
from PIL import Image,ImageDraw,ImageFilter
def etiket(m):
    # Satır parçalarını birleştirerek bağlı bölge bulur.
    P=list(range(1)); L=np.zeros(m.shape,int)
    def kok(a):
        while P[a]!=a: P[a]=P[P[a]]; a=P[a]
        return a
    on=[]
    for y in range(m.shape[0]):
        d=np.flatnonzero(np.diff(np.concatenate([[0],m[y].astype(np.int8),[0]]))); yeni=[]
        for x0,x1 in zip(d[::2],d[1::2]):
            n=0
            for a,b,c in on:
                if a<x1 and b>x0: n=kok(c) if not n else n; P[kok(c)]=n
            if not n: P.append(len(P)); n=len(P)-1
            L[y,x0:x1]=n; yeni.append((x0,x1,n))
        on=yeni
    return np.array([kok(i) for i in range(len(P))])[L]
SEC=[("005.png",700,770),("059.png",350,350),("063.png",1400,700),("036.png",740,400)]
S=Image.new("RGBA",(1280,320))
for n,(ad,x,y) in enumerate(SEC):
    im=Image.open(pathlib.Path(sys.argv[1])/ad).convert("RGB"); k=np.asarray(im.resize((480,270))).astype(int); L=etiket(k[...,1]-np.maximum(k[...,0],k[...,2])<70); m=Image.fromarray(((L==L[y//4,x//4])*255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3)).resize(im.size,Image.BILINEAR)
    f=np.asarray(im).astype(np.float32); ex=f[...,1]-np.maximum(f[...,0],f[...,2]); a=np.clip((150-ex)/80,0,1)*(np.asarray(m)>100); f[...,1]=np.minimum(f[...,1],np.maximum(f[...,0],f[...,2])+45)
    g=f.mean(-1); p=np.percentile(g[a>.9],96); f=np.clip(f*(232/p)*np.array([.86,1.0,.82]),0,255); z=Image.fromarray(np.dstack([f,a*255]).astype(np.uint8)); z=z.crop(z.getchannel("A").getbbox()); o=300/max(z.size); z=z.convert("RGBa").resize((int(z.width*o),int(z.height*o)),Image.LANCZOS).convert("RGBA"); S.paste(z,(n*320+160-z.width//2,160-z.height//2))
S.save(sys.argv[2],optimize=True); C=Image.new("RGB",S.size,(60,40,80)); C.paste(S,(0,0),S); C.save(sys.argv[3])

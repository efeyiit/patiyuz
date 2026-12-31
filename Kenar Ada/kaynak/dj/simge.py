# Kulaklıklı Pati simgesi. Kullanım: simge.py <dj klasörü> <çıktı.ico> [kontrol.png]. Yerleşim Kedi.cs'teki kafayla aynıdır.
import sys,io,struct,pathlib
from PIL import Image,ImageFilter
d=pathlib.Path(sys.argv[1]); O=2; K=Image.new("RGBA",(1500,1600))
def koy(ad,x,y,w,h,ayna=False):
    i=Image.open(d/f"{ad}.png").convert("RGBA").resize((round(w*O),round(h*O)),Image.LANCZOS); i=i.transpose(Image.FLIP_LEFT_RIGHT) if ayna else i; K.alpha_composite(i,(round((x+200)*O),round((y+200)*O)))
koy("bant",-48,-28,546,284); koy("bas",-130,-153,640,698); y=Image.open(d/"yastik.png"); h=250; w=h*y.width/y.height
koy("yastik",2-w/2,262-h/2,w,h,True); koy("yastik",448-w/2,262-h/2,w,h)
K=K.crop(K.getchannel("A").point(lambda v:255 if v>150 else 0).getbbox()); n=max(K.size); T=Image.new("RGBA",(n,n)); T.alpha_composite(K,((n-K.width)//2,(n-K.height)//2)); B=(256,128,64,48,32,24,16); P=[]
for b in B:
    i=T.convert("RGBa").resize((b,b),Image.LANCZOS).convert("RGBA"); i=i.filter(ImageFilter.UnsharpMask(.6,70,0)) if b<=48 else i; f=io.BytesIO(); i.save(f,"PNG"); P.append((b,i,f.getvalue()))
o=6+16*len(P); c=struct.pack("<HHH",0,1,len(P))
for b,_,v in P: c+=struct.pack("<BBBBHHII",b%256,b%256,0,0,1,32,len(v),o); o+=len(v)
pathlib.Path(sys.argv[2]).write_bytes(c+b"".join(v for *_,v in P))
if len(sys.argv)>3:
    Z=Image.new("RGB",(1200,600),(32,34,40)); Z.paste((238,240,243),(0,300,1200,600))
    for r in (0,1):
        x=20
        for b,i,_ in P: Z.paste(i,(x,r*300+20),i); x+=b+24
        q=P[4][1].resize((192,192),Image.NEAREST); Z.paste(q,(x,r*300+20),q)
    Z.save(sys.argv[3])

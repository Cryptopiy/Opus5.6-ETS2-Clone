"""Original maritime identification, working deck labels and drafts."""
from pathlib import Path
from PIL import Image,ImageFont,ImageDraw
from prepare import mipmap
root=Path("Source/Textures")
def font(h,b=True):
    return ImageFont.truetype(str(Path('Source/Fonts')/('BarlowCondensed-Bold.ttf' if b else 'BarlowCondensed-SemiBold.ttf')),h)
out=Image.new("RGBA",(2048,1024),(0,0,0,0))
for i in range(16):
    block=Image.new('RGBA',(512,256))
    d=ImageDraw.Draw(block)
    def title(pos,s,h,fill='#eeefe4',maxw=472,b=True):
        f=font(h,b)
        if f.getlength(s)>maxw:f=font(int(h*maxw/f.getlength(s)),b)
        d.text(pos,s,font=f,anchor="mm",fill=fill)
    names=['SUNDHOLM','FENNA','BIRKA             N','S   O   L   V   I   K','TYSFOSS','MERHAUS','KVARØ','SANDA II','SKANSEN','LESPAN']
    if i<10:
        title((256,101),names[i],147)
        if i!=0:title((256,209),'N  O  R  D  H  A  F  E  N',47,b=False)
        else:d.rectangle((14,169,494,176),'#e3e1cf')
    elif i==10:
        for j in range(4):
            x=51+j*119; y=30
            d.polygon([(x-46,43),(x+18,43),(x+46,125),(x-18,125)],fill='#eeede1')
        title((255,204),'NORDGATE   /   KAI  8',71)
    elif i==11:
        d.rectangle((19,53,493,206),'#ebbd3f')
        title((256,125),'KEEP CLEAR',111,'#25272a')
    elif i==12:
        for j in range(3):
            y=39+j*66
            d.line((154,y,354,y),'#e9ebdd',6)
        d.line((154,38,154,172),'#e9ebdd',6)
        d.line((354,38,354,172),'#e9ebdd',6)
        d.ellipse((193,112,319,238),outline='#e9ebdd',width=9)
        title((100,168),'N',66)
        title((400,168),'R',66)
    elif i==13:
        d.rectangle((12,8,498,248),'#96462e')
        title((251,82),'REDNINGS',89)
        title((262,182),'FLÅTE',103)
    elif i==14:
        title((253,126),'FJORDLINK',151,'#15455f')
    else:
        d.ellipse((161,34,350,223),outline='#e6ece7',width=18)
        d.polygon([(194,126),(253,74),(315,126),(256,190)],'#d6a559')
        d.rectangle((178,115,334,137),'#1e2d38')
    out.paste(block,(512*(i%4),256*(i//4)))
fname=root/'vessel.png'
out.save(fname)
mipmap(fname,True)
print(fname)

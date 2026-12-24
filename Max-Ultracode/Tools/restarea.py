"""Bus stop and service area graphics for A82. Barlow Condensed under OFL."""
from pathlib import Path
from PIL import Image,ImageFont,ImageDraw
from prepare import mipmap
root=Path("Source/Textures")
navy="#173343"; yellow="#ffad2a"; milk="#f5f1e7"
def font(size,bold=True):
    return ImageFont.truetype(str(Path('Source/Fonts')/('BarlowCondensed-Bold.ttf' if bold else 'BarlowCondensed-SemiBold.ttf')),size)
out=Image.new("RGBA",(2048,1024))
for j in range(16):
    patch=Image.new("RGBA",(512,256));d=ImageDraw.Draw(patch)
    def clear(col):d.rectangle((0,0,512,256),col)
    def text(s,h=96,x=256,y=119,c=milk,b=True):
        f=font(h,b)
        if f.getlength(s)>478:f=font(int(h*478/f.getlength(s)),b)
        d.text((x,y),s,font=f,anchor="mm",fill=c)
    if j in (0,1):
        if j==0:clear(navy)
        for k in range(3):
            x=34+k*32
            d.polygon([(x,174),(x+31,74),(x+56,74),(x+25,174)],yellow)
        text('WEG',188,326,114)
    if j==2:
        text('W I N D E C K',148)
    if j==3:
        text('KAFFEE   /   BISTRO',71,y=82)
        text('FRÜHSTÜCK  BIS  11',51,y=174,c=yellow,b=False)
    if j in (4,5,6):
        clear(navy)
        name,price=[('DIESEL','1.63⁹'),('E5','1.79⁹'),('E10','1.72⁹')][j-4]
        text(name,71,113,113,c=milk)
        text(price,125,351,113,c=yellow)
        d.rectangle((15,217,495,220),fill="#627986")
    if j==7:
        clear(navy);text('LKW   /   DIESEL',104)
    if j==8:
        clear('#adae96');text("  113,68   €",92,y=56,c=navy)
        text("    62,01   L",86,y=174,c=navy)
    if j in (9,10,11,12):
        clear(["#184677","#375b46","#693a2d","#155b77"][j-9])
        text(["P   LKW","Luft   ·   Wasser","BISTRO","Ausfahrt"][j-9],122)
    if j in (13,14,15):
        clear("#182026")
        word=["BAUSTELLE","AUSFAHRT","ABSTAND"][j-13]
        text(word,96,y=67,c="#f1bc49")
        text(["STAU   2 km","WIESEN","HALTEN"][j-13],98,y=171,c=milk)
        for k in range(4,255,6):d.line((0,k,512,k),fill="#121518",width=1)
    out.paste(patch,((j%4)*512,(j//4)*256))
out.save(root/"restarea.png")
mipmap(root/"restarea.png",True)

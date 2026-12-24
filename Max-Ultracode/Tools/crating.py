"""Print master for shipping seals, waytags and cases. Dimensions in pixels."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
from prepare import mipmap
root=Path("Source/Textures")
atlas=Image.new("RGBA",(2048,2048))
ivory="#ebe5cf"
black="#191714"
red="#a52912"
gold="#edb02c"
ink="#312924"
def text(s,x,y,size,fill=black,anchor="mt",maxw=918,cond=True):
    while True:
        f=ImageFont.truetype(str(Path('Source/Fonts')/('BarlowCondensed-Bold.ttf' if cond else 'GolosText.ttf')),size)
        if not cond:f.set_variation_by_axes([831])
        if f.getlength(s)<=maxw or size<10:break
        size-=1
    d.text((x,y),s,font=f,anchor=anchor,fill=fill)
def start(bg=None):
    global d,label
    label=Image.new("RGBA",(1024,512),bg)
    d=ImageDraw.Draw(label)
def end(i):
    atlas.paste(label,(1024*(i%2),512*(i//2)))
start()
text("OSTKAI",512,36,195,black,cond=False)
text("0300724",512,249,221)
end(0)
start(ivory)
d.rectangle((5,5,1018,505),outline=black,width=12)
text("VORSICHT   /   CAUTION",508,35,142,red)
text("BEIDE TÜREN SICHERN",508,196,120)
text("SECURE BOTH DOORS",508,337,120)
end(1)
start(ivory)
text("LAGERRAUM    •    TOR  07",512,29,111,ink)
text("SOLVIK   |   OK – 3528.04",512,151,108)
for i in range(117):
    x=48+8*i
    if (i*i+17*i+57)%41<23:
        d.rectangle((x,266,x+4+(i%7),454),fill=ink)
text("S V 1 4  7 0 2 6  9 2 8 6  0 3 0 0 7 2 4",512,464,48)
end(2)
start()
for i in range(2):
    x=302+420*i
    d.polygon([(x-158,212),(x,24),(x+158,212),(x+62,212),(x+62,415),(x-62,415),(x-62,212)],ink)
d.rectangle((113,444,911,492),ink)
end(3)
start()
text("ENDLAGER   5B",37,17,141,ink,'lt')
text("SER.   668 / NW  7632",39,174,107,ink,'lt')
text("TEIL       02 – 04",39,295,101,ink,'lt')
text("FREMDTEILE        K – 47",39,411,87,ink,'lt')
end(4)
start()
d.rectangle((45,7,980,503),outline=ink,width=18)
text("KAMMWEG",512,41,151,ink,cond=False)
text("SCHWERTRANSPORT",512,201,133,ink)
text("HUBPUNKT  |  LIFT HERE",512,359,103,ink)
end(5)
start()
d.pieslice((32,54,557,698),180,360,fill=ink)
for i in range(4):
    x=32+131*i
    d.ellipse((x,285,x+134,366),fill=(0,0,0,0))
for i in range(5):
    x=167+62*i
    d.line((x+44,27,x,98),ink,13)
d.line((294,282,294,430),ink,22)
d.arc((153,358,294,487),0,180,ink,22)
d.ellipse((649,47,980,375),outline=ink,width=15)
for i in range(2):
    d.pieslice((647,47,980,377),i*180,i*180+90,fill=ink)
d.line((813,16,813,424),ink,12)
d.line((610,211,1001,211),ink,12)
end(6)
start()
text("KAMMWEG",24,160,119,ivory,'lt',483,False)
text("Spezialtransport",539,180,99,ivory,'lt',459)
end(7)
out=root/"manifest.png"
atlas.save(out)
mipmap(out,True)

"""Printwork for semi-trailers. All dimensions below are atlas pixels."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
from prepare import mipmap
root=Path("Source/Textures")
atlas=Image.new("RGBA",(2048,2048))
dark='#1b1b1d'
white='#e5e3d8'
orange='#d6671f'
def text(s,x,y,size,ink=dark,anchor='lt',maxwidth=980,weight=760,cond=False):
    while True:
        f=ImageFont.truetype(str(Path('Source/Fonts')/('BarlowCondensed-Bold.ttf' if cond else 'GolosText.ttf')),size)
        if not cond:f.set_variation_by_axes([weight])
        if f.getlength(s)<=maxwidth or size<10:break
        size-=1
    d.text((x,y),s,font=f,anchor=anchor,fill=ink)
def slash(x,y,height):
    w=height*.36
    d.polygon([(x,y+height),(x+w*1.14,y),(x+w*2.18,y),(x+w*1.04,y+height)],orange)
def mark(x,y,size):
    for i in range(3):slash(x+i*size*.434,y,size)
def start():
    global d,label
    label=Image.new('RGBA',(1024,512))
    d=ImageDraw.Draw(label)
def end(i):
    atlas.paste(label,(1024*(i%2),512*(i//2)))
start()
mark(28,27,170)
text("KAMMWEG",24,222,174,maxwidth=972,weight=837)
text("LOGISTIK",24,362,174,maxwidth=972,weight=837)
end(0)
start()
for i,n in enumerate(['80','90']):
    x=260+500*i
    d.ellipse((x-228,28,x+228,484),fill=white,outline='#c0bdb4',width=4)
    d.ellipse((x-221,35,x+221,477),outline='#a81a1d',width=32)
    text(n,x,239,283,dark,'mm',320,cond=True)
end(1)
start()
text('OSTKAI',27,36,255,white,maxwidth=742,weight=865)
slash(794,36,173)
text('C A R G O    /    N O R D T E R M I N A L',36,286,56,white,maxwidth=910)
end(2)
start()
# Identifier and check digit are generated as a set, including the letter weights.
def check(n):
    numbers=[i for i in range(10,40) if i%11]
    return str(sum((int(ch) if ch.isdigit() else numbers[ord(ch)-65])*(1<<i) for i,ch in enumerate(n))%11%10)
identifier='OKWU458732'
text('OKWU   458732',24,57,195,white,maxwidth=811,cond=True)
d.rectangle((852,23,997,224),outline=white,width=7)
text(check(identifier),925,57,193,white,'mt',cond=True)
text('42G1',24,275,194,white,cond=True)
end(3)
start()
for j,(name,value,lb) in enumerate((("MAX. GROSS","30 480 KG","67 200 LB"),("TARE","3 720 KG","8 200 LB"),("NET","26 760 KG","59 000 LB"))):
    text(name,29,25+j*159,87,white,maxwidth=428,cond=True)
    text(value,986,25+j*159,87,white,'rt',cond=True)
    text(lb,986,98+j*159,87,white,'rt',cond=True)
end(4)
start()
d.rounded_rectangle((7,7,1017,505),radius=27,fill='#d8d6ca',outline=dark,width=7)
mark(68,45,65)
text('KAMMWEG   LOGISTIK',223,52,61)
for j,(a,b) in enumerate([('FAHRGESTELL','KW-T 0417'),('INHALT','32 000 L'),('ZUL. GESAMT','36 000 KG'),('BAUJAHR','2019')]):
    y=143+j*84
    d.line((38,y-10,991,y-10),dark,5)
    text(a,78,y,72,cond=True)
    text(b,928,y,72,anchor='rt',cond=True)
end(5)
start()
d.rounded_rectangle((12,8,1012,504),21,'#ba540e',outline=dark,width=16)
d.line((14,244,1010,244),dark,19)
text('3 0',512,38,243,dark,'mt',cond=True)
text('1 2 0 2',512,279,246,dark,'mt',cond=True)
end(6)
start()
d.rectangle((13,13,1010,499),'#424542',outline='#9b9b8a',width=9)
text('DE   —   CSC  415 / 2024',50,47,83,white,cond=True)
for j,line in enumerate(('TYP          OK - 42  •  STEEL   /   1AA','ZUL. GES. GEWICHT      30 480  KG','STAPELLAST   1.8 G       192 000  KG','PRÜFUNG      10 / 2026     NR.  11648')):
    text(line,53,154+j*81,68,white,cond=True)
end(7)
out=root/'waymarks.png'
atlas.save(out)
mipmap(out,True)

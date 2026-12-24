"""Print and stencil atlas for the fictional Nordhafen free port. Original artwork."""
from pathlib import Path
from PIL import Image,ImageFont,ImageDraw
from prepare import mipmap
root=Path("Source/Textures")
def font(h,b=True):
    return ImageFont.truetype(str(Path('Source/Fonts')/('BarlowCondensed-Bold.ttf' if b else 'BarlowCondensed-SemiBold.ttf')),h)
paper='#edece3'; black='#171e24'; orange='#eea52a'; sea='#13505d'
out=Image.new("RGBA",(2048,2048),(0,0,0,0))
for i in range(32):
    block=Image.new('RGBA',(512,256))
    d=ImageDraw.Draw(block)
    def title(pos,s,h,fill=paper,maxw=478,b=True):
        f=font(h,b)
        if f.getlength(s)>maxw:f=font(int(h*maxw/f.getlength(s)),b)
        d.text(pos,s,font=f,anchor="mm",fill=fill)
    if i==0:
        for j in range(4):
            w=69-j*13; y=66+j*31
            for sign in (-1,1):
                d.polygon([(90+sign*7,y),(90+sign*w,y),(90+sign*(w-11),y+22),(90+sign*7,y+22)],paper)
        title((334,99),'OSTKAI',113,paper,306)
        title((331,183),'L I N I E    •    F R A C H T',34,paper,272,False)
    elif i==1:
        for j in range(3):d.polygon([(10+j*39,190),(60+j*39,65),(89+j*39,65),(39+j*39,190)],paper)
        title((341,121),'NALVIK',106,paper,281)
    elif i==2:
        for k in range(3):
            y=72+k*38
            d.polygon([(20,y+26),(92,y),(198,y+1),(128,y+26)],paper)
        title((351,125),'ORKAN',107,paper,258)
    elif i==3:
        title((255,102),'BRENN   43',116,paper)
        d.rectangle((39,172,476,184),paper)
    elif i<8:
        code=['NLSU  785045  1','ODRU  042863  9','NKQU  462316  0','BRSU  347872  6'][i-4]
        title((256,82),code,89)
        title((270,179),'45 G1   •   9’ 6”',66,paper,482,False)
    elif i==8:
        for j,label in enumerate(['MAX. GROSS    30 480 KG','TARE                   3 600 KG','NET                    26 880 KG','CU. CAP.               67.7 M³']):
            title((256,31+j*50),label,48,paper,480,False)
    elif i==9:
        d.polygon([(142,222),(256,25),(370,222)],orange)
        d.polygon([(153,216),(256,34),(359,216)],outline=black,width=9)
        title((256,138),'!',143,black)
    elif i==10:
        for j in range(4):
            d.rectangle((12+j*128,11,101+j*128,244),orange)
        for j in range(-2,6):
            x=j*128
            d.polygon([(x-65,244),(x,244),(x+128,11),(x+63,11)],black)
    elif i==11:
        d.rectangle((16,12,495,241),sea)
        title((256,96),'NORDHAFEN',98)
        title((256,181),'C O N T A I N E R    T E R M I N A L',36,orange,446)
    elif i<28:
        d.rectangle((130,8,382,248),paper,black,7)
        title((256,117),str(i+1).zfill(2),203,black,214)
    elif i==28:
        d.rectangle((8,8,504,248),black)
        title((256,66),'KAI  04 – 08',101)
        title((256,177),'LOGISTIK  NORD',61,orange)
    elif i==29:
        d.rectangle((8,8,504,248),paper,black,6)
        title((256,75),'HAFENBAHN',94,black)
        title((256,173),'STOP    |    AUSFAHRT',57,black)
    elif i==30:
        d.rectangle((8,8,504,248),'#343c47')
        title((256,85),'F E R N A',127)
        title((256,188),'RHEIN-LINIE',53,paper)
    else:
        d.rectangle((8,8,504,248),'#ad452c')
        title((256,81),'REVARA',126)
        title((256,189),'LOGISTICS  •  EUROPA',47,paper)
    out.paste(block,(512*(i%4),256*(i//4)))
p=root/'harbour.png';out.save(p);mipmap(p,True)

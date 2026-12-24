"""Workshop graphics, printed transfers for objects and walls, 16 cells."""
from PIL import Image,ImageFont,ImageDraw
from pathlib import Path
src=Path('Source')
def font(px):
    return ImageFont.truetype(str(src/'Fonts'/'BarlowCondensed-Bold.ttf'),px)
navy='#183045'; white='#eef0e7'; orange='#eea115'
out=Image.new("RGBA",(2048,1024))
for j in range(16):
    cell=Image.new('RGBA',(512,256));d=ImageDraw.Draw(cell)
    def fill(c):d.rectangle((0,0,511,255),c)
    def say(text,x=256,y=119,size=110,c=white):
        f=font(size)
        if f.getlength(text)>476:f=font(int(size*476/f.getlength(text)))
        d.text((x,y),text,anchor='mm',font=f,fill=c)
    if j<4:
        fill(navy);say(f'0{j+1}',size=224);d.rectangle((0,236,512,256),orange)
    elif j==4:
        fill(navy);say('KAMMWEG',y=77,size=122)
        say('N U T Z F A H R Z E U G E',y=184,size=41,c=orange)
    elif j==5:
        fill(white);say('STAHLZUG',y=65,size=99,c=navy)
        say('10 000 kg',y=177,size=102,c=navy)
    elif j==6:
        fill('#dd8e14')
        for k in range(-2,6):d.polygon([(k*124,0),(k*124+60,0),(k*124+182,255),(k*124+122,255)],'#272825')
    elif j==7:
        fill('#ea9b19')
        d.polygon([(20,219),(117,31),(217,219)],'#0d151a')
        d.polygon([(36,207),(117,50),(196,207)],'#efa520')
        say('!',117,150,129,'#1c1c17')
        say('STOP',358,116,112,navy)
    elif j==8:
        fill('#d5d5cb');say('HYDRAULIK',y=69,size=86,c=navy)
        d.rectangle((15,129,497,245),navy)
        say('ISO VG 46',y=180,size=82,c=white)
    elif j==9:
        fill('#d9d2c0');d.rectangle((14,12,498,159),'#b92b26')
        say('T R A K T',y=73,size=118);say('15W-40   /   208 L',y=195,size=59,c='#352926')
    elif j==10:
        fill('#167457');say('AUSGANG  →',size=88);d.rectangle((9,9,502,246),outline=white,width=7)
    elif j==11:
        fill(navy);say('STEINJOCH',y=82,size=115);say('W E R K S T A T T',y=181,size=59,c=orange)
    elif j==12:
        fill('#8f2722');say('FEUERLÖSCHER',size=76);d.rectangle((7,7,504,248),outline=white,width=6)
    elif j==13:
        fill('#1e4058');say('SERVICE',size=143)
    elif j==14:
        fill('#ded9c8');say('5 bar',size=205,c='#1b2b36')
    else:
        fill('#cc9229');say('MAX    6,2 m',size=93,c='#211d1e')
    out.alpha_composite(cell,(j%4*512,j//4*256))
out.save(src/'Textures'/'depot.png')

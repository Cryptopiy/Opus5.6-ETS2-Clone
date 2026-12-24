"""Print plates, route markers, carrier liveries and upholstery markings for NPC vehicles.
Designed in a 512 by 256 cell so the long-edge print remains sharp at an oblique angle."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import math
from prepare import mipmap
root=Path("Source/Textures")
navy="#122336"; cream="#f9f9e9";volta="#d8e832"
def typeface(height,bold=True):
    return ImageFont.truetype("Source/Fonts/BarlowCondensed-"+("Bold" if bold else "SemiBold")+".ttf",height)
def panel(color=(0,0,0,0)):
    global cell,d
    cell=Image.new("RGBA",(512,256),color)
    d=ImageDraw.Draw(cell)
def letter(x,y,t,h,col=cream,w=473,bold=True):
    f=typeface(h,bold)
    if f.getlength(t)>w:f=typeface(int(h*w/f.getlength(t)),bold)
    d.text((x,y),t,fill=col,font=f,anchor="mm")
def save(board,name):
    f=root/(name+".png")
    board.save(f);mipmap(f,True)
def distance():
    sheet=Image.new("RGBA",(2048,2048))
    for j in range(64):
        panel()
        d.rounded_rectangle((14,9,497,246),26,"#0a498c",cream,8)
        if j<17: km=0.2*j
        elif j<52: km=16.2+0.2*(j-17)
        else: km=28.8+0.1*(j-52)
        letter(256,108,("{:.1f}".format(km)).replace(".",","),210,cream,432)
        sheet.paste(cell.resize((256,256),Image.Resampling.LANCZOS),(j%8*256,j//8*256))
    save(sheet,"miles")
def fleet():
    sheet=Image.new("RGBA",(2048,2048))
    for j in range(32):
        panel()
        if j<16:
            t=["RA   32 41","KA   6302","BE  482  MR","KW   4846","KS   6981","PL   83 92","NH   7882","OS   9640",
               "WH   6345","LT  386  VK","FA   2445","GU   8597","ZA   3081","VR  827 ND","PD   0369","PD   0391"][j]
            country="DNFDDNDFDACDDIDD"[j]
            d.rounded_rectangle((1,1,510,254),16,"#eeefe6","#171919",7)
            d.rounded_rectangle((10,7,60,248),5,"#174791")
            letter(35,180,country,74,w=43)
            for i in range(12):
                x=35+18*math.cos(math.tau*i/12);y=69+38*math.sin(math.tau*i/12)
                d.ellipse((x-2,y-5,x+2,y+5),"#ebc943")
            letter(284,103,t,252,"#141a21",411)
            for y in (47,173):
                d.ellipse((177,y-17,193,y+16),"#949d98",navy)
        elif j==16:
            for i in range(3):
                x=i*58+20
                d.polygon([(x,118),(x+40,65),(x+95,65),(x+55,118)],"#f5ad45")
            letter(304,85,"V I A L",115,"#223a4e",311)
            letter(266,170,"F L O T T E   /   E U R O P A",49,"#35475b",482)
        elif j==17:
            for i in range(2):
                start=i*245
                d.polygon([(start+15,42),(start+100,42),(start+230,118),(start+152,118)],"#ac4821")
                d.polygon([(start+162,130),(start+237,130),(start+99,215),(start+20,215)],"#253b44")
        elif j==18:
            letter(256,113,"P O L I Z E I",116,cream,481)
        elif j==19:
            panel("#305591")
            for i in range(-2,4):d.polygon([(i*194,256),(i*194+92,256),(i*194+254,0),(i*194+162,0)],volta)
        elif j==20:
            letter(256,94,"L Y N G",115,"#b5dae0")
            letter(256,181,"T R A N S P O R T",61,"#88bcc4")
        elif j==21:
            panel("#9b3423")
            for j2 in range(-2,3):
                for side in (-1,1):
                    d.polygon([(256,y+j2*113) if not x else (256+256*side,y+j2*113+166)
                             for x,y in [(0,0),(1,0),(1,61),(0,61)]],"#efd640")
        elif j==22:
            panel("#273446")
            letter(256,49,"A 82   •    RICHTUNG SÜD",68,"#afc9df")
            letter(256,158,"LINDENAU",128)
        elif j==23:
            panel("#1b2326")
            letter(272,55,"UNFALL",102,"#ffc259")
            letter(260,171,"SPUR WECHSELN",94,cream)
        elif j<=29:
            info=["01","04","07","11","13","18"][j-24]
            letter(256,109,info,234,"#f1e7c7")
        elif j==30:
            letter(256,55,"NORDHAFEN",110,"#33495b")
            letter(256,171,"FRACHTDIENST",92,"#29776a")
        else:
            letter(256,53,"AS 41",112,cream)
            letter(256,162,"STEINJOCH",81,"#f6c361")
        sheet.paste(cell,(j%4*512,j//4*256))
    save(sheet,"fleet")
distance();fleet()

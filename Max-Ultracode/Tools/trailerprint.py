"""Fleet stencils. Cells contain no environmental lighting or displacement."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
from prepare import mipmap
root=Path("Source/Textures")
navy="#203858"; pearl="#eceade"; carmine="#aa1e26"
def typeface(h,bold):
    return ImageFont.truetype("Source/Fonts/BarlowCondensed-"+("Bold" if bold else "SemiBold")+".ttf",h)
def letter(x,y,t,h,col=pearl,width=974,bold=True,italic=0):
    # Fitting is intentional for the compressed ISO stencils.
    f=typeface(h,bold)
    x0,y0,x1,y1=f.getbbox(t)
    tile=Image.new("RGBA",(x1-x0+6,y1-y0+6))
    ImageDraw.Draw(tile).text((3-x0,3-y0),t,fill=col,font=f)
    tile=tile.resize((int(width-int(italic)),tile.height),Image.Resampling.LANCZOS)
    if italic:
        tile=tile.transform((int(width),tile.height),Image.Transform.AFFINE,
            (1,italic/tile.height,-italic,0,1,0),Image.Resampling.BICUBIC)
    c.alpha_composite(tile,(int(x-tile.width/2),int(y-tile.height/2)))
def iso(x,y,value):
    letter(x,y,value,87,"#f2ede1",324,False)
def roundel(t,x):
    d.ellipse((x-201,55,x+201,457),"#f3f3e8",carmine,43)
    letter(x,252,t,305,"#15191c",242)
atlas=Image.new("RGBA",(4096,2048))
for n in range(16):
    c=Image.new("RGBA",(1024,512))
    d=ImageDraw.Draw(c)
    if n==0:
        d.polygon([(34,428),(493,79),(563,79),(530,229),(982,43),(457,404),(410,404),(463,228)],pearl)
    elif n==1:
        letter(512,256,"VIAL",554,pearl,891,True,84)
    elif n==2:
        letter(512,241,"CORDA",408,"#164176",941,True,64)
        d.polygon([(59,430),(956,430),(946,468),(49,468)],carmine)
    elif n==3:
        letter(512,249,"LYNG",486,"#e4e6d9",978,True)
    elif n==4:
        letter(480,147,"LYGU   804127",194,pearl,828,False)
        d.rectangle((928,73,992,220),outline=pearl,width=8)
        letter(960,147,"7",165,pearl,42)
        letter(209,360,"45G1",203,pearl,280,False)
    elif n==5:
        for j,(field,w1,w2) in enumerate([("MAX. GROSS","32 500 KG","71 650 LB"),("TARE","3 800 KG","8 380 LB"),
                                            ("NET","28 700 KG","63 270 LB"),("CU. CAP.","76.4 M3","2 700 CU.FT.")]):
            y=39+124*j
            letter(249,y,field,68,pearl,425,False)
            letter(745,y,w1,68,pearl,391,False)
            letter(745,y+55,w2,68,pearl,391,False)
    elif n==6:
        d.polygon([(49,467),(975,467),(512,42)],"#fbb31a","#272624",14)
        letter(509,261,"2.9 m",115,"#211f1e",216)
        letter(509,380,"9' 6\"",117,"#211f1e",249)
    elif n==7:
        roundel("70",256);roundel("80",768)
    elif n==8:
        d.rounded_rectangle((14,11,1010,499),22,"#cecbc5","#38393a",9)
        for j,t in enumerate(("CSC SAFETY APPROVAL   /   DK  51 6830","IDENTIFICATION No.   2436 0577",
                          "MAXIMUM GROSS    32 500 kg    71 650 lb","STACKING LOAD    192 000 kg   423 280 lb",
                          "RACKING TEST FORCE   150 kN","ACEP 34.107    2023 • 2028")):
            letter(509,60+j*78,t,60,"#212426",825,False)
    elif n==9:
        d.rectangle((4,4,1020,508),"#1c1f23")
        for j in range(5):
            x=25+j*226
            d.polygon([(x-65,512),(x+34,512),(x+255,0),(x+152,0)],"#e3b438")
    elif n in (10,11):
        d.rectangle((0,0,1023,511),"#e2dacd")
        for j in range(-3,4):
            x=-203+j*1024
            u=-2324 if n==10 else 2324
            d.polygon([(x,0),(x+512,0),(x+u+512,512),(x+u,512)],"#b72028")
    elif n==12:
        for j,col in enumerate((navy,carmine)):
            d.polygon([(62+181*j,270),(184+181*j,66),(343+181*j,67),(223+181*j,269)],col)
        letter(633,344,"LAGER  •  NORD",143,navy,644,True)
    elif n==13:
        letter(516,139,"H  E  L  V  A",209,"#d1d1cb",877)
        letter(516,358,"T  R  A  N  S  I  T",121,"#edcc59",882)
    elif n==14:
        letter(512,189,"A R C T I S  /  1700",183,navy,958,True,13)
        letter(512,365,"DIESEL • ELECTRIC",139,"#38536d",925,False)
    else:
        d.rounded_rectangle((8,5,1016,507),35,"#f2f0de","#223542",15)
        letter(502,158,"F R C",295,"#1b4574",652)
        letter(502,395,"06 • 29",170,"#1b4574",584)
    atlas.paste(c,((n%4)*1024,(n//4)*512))
f=root/"carrier.png"
atlas.save(f)
mipmap(f,True)

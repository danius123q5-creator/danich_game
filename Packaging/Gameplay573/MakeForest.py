"""Original branch cutouts, bark and ground textures. All textures are deterministic."""
from pathlib import Path
import random, math
import numpy as np
from PIL import Image,ImageDraw

folder=Path(__file__).parent
random.seed(5741)
for pine in (True,False):
    image=Image.new("RGBA",(512,512))
    pen=ImageDraw.Draw(image)
    def twig(x,y,angle,length,depth):
        end=(x+math.cos(angle)*length,y+math.sin(angle)*length)
        pen.line((x,y,*end),fill=(83,73,51,255),width=max(2,depth*2))
        for j in range(1,20):
            t=j/20
            a=x+(end[0]-x)*t; b=y+(end[1]-y)*t
            for side in (-1,1):
                ang=angle+side*random.uniform(.52,1.16)
                if depth and j in (5,10,15,19):
                    twig(a,b,ang,length*(.45 if pine else .51),depth-1)
                if depth>1: continue
                shade=random.randrange(30,75)
                size=random.uniform(10,23) if pine else random.uniform(8,17)
                dx=math.cos(ang)*size;dy=math.sin(ang)*size
                width=.12 if pine else .43
                pen.polygon([(a,b),(a+dx*.47-dy*width,b+dy*.47+dx*width),(a+dx,b+dy),(a+dx*.5+dy*width,b+dy*.5-dx*width)],fill=(shade+1,shade+27,shade-9,255))
        return end
    twig(256,496,-math.pi/2,270,2)
    image.resize((256,256),Image.Resampling.LANCZOS).save(folder/("FieldSpruce.png" if pine else "FieldLeaves.png"))

size=512
rng=np.random.default_rng(41)
yy,xx=np.mgrid[:size,:size]/size
def field(cells, stretch=1):
    grid=rng.random((max(2,int(cells/stretch)),cells)); a=xx*grid.shape[1];b=yy*grid.shape[0]
    u=a%1;v=b%1;u=u*u*(3-2*u);v=v*v*(3-2*v);i=a.astype(int);j=b.astype(int)
    def g(di,dj):return grid[(j+dj)%grid.shape[0],(i+di)%grid.shape[1]]
    return ((1-u)*g(0,0)+u*g(1,0))*(1-v)+((1-u)*g(0,1)+u*g(1,1))*v
grain=field(5)*.36+field(14)*.30+field(47)*.18+field(118)*.16
debris=field(160); luminance=(grain-.48)*1.15+(debris-.52)*.20
ground=np.array([111,119,86])+luminance[...,None]*np.array([105,100,70])
stones=np.clip((debris-.75)*3.4,0,1)[...,None]
ground=ground*(1-stones*.53)+np.array([152,143,115])*stones*.53
Image.fromarray(np.uint8(np.clip(ground,0,255))).save(folder/"FieldGround.jpg",quality=94)
ridges=field(39,6)*.48+field(95,7)*.26+field(13,5)*.26
bark=np.array([63,57,46])+(ridges[...,None]-.35)*np.array([103,89,67])+rng.normal(0,4,(size,size,1))
Image.fromarray(np.uint8(np.clip(bark,0,255))).save(folder/"FieldBark.jpg",quality=92)

size=1536
yy,xx=np.mgrid[:size,:size]/size
macro=field(6)*.35+field(17)*.30+field(39)*.19+field(103)*.10+field(340)*.06
soil=np.clip((macro-.46)*4.8,0,1)[...,None]
field_color=np.array([80,105,70])*(1-soil)+np.array([130,125,94])*soil
field_color+=(field(540)[...,None]-.5)*21
Image.fromarray(np.uint8(np.clip(field_color,0,255))).save(folder/"FieldMeadow.jpg",quality=92)

size=256
yy,xx=np.mgrid[:size,:size]/size
ripple=np.sin(2*np.pi*(yy*13+np.sin(2*np.pi*(xx*2+yy))*.48))+np.sin(2*np.pi*(xx*3+yy*21))*.30
shine=np.clip((ripple-.75)*2.5,0,1)
water=np.array([68,102,112])+(ripple*.05+shine*.17)[...,None]*np.array([115,130,136])
Image.fromarray(np.uint8(water)).save(folder/"FieldWater.jpg",quality=94)
gravel=field(22)*.32+field(99)*.36+rng.random((size,size))*.32
road=np.array([117,107,90])+(gravel[...,None]-.5)*np.array([91,85,75])
Image.fromarray(np.uint8(road)).save(folder/"FieldGravel.jpg",quality=94)
fine=field(210,19)*.45+rng.random((size,size))*.23+field(18,8)*.32
steel=173+fine*65
Image.fromarray(np.uint8(steel)).convert("RGB").save(folder/"FieldSteel.jpg",quality=94)
bands=np.sin(2*np.pi*(xx*13+np.sin(yy*2*np.pi)*.7+field(9,4)*1.8))
wood=196+bands*23+(fine-.5)*34
Image.fromarray(np.uint8(wood)).convert("RGB").save(folder/"FieldWood.jpg",quality=95)

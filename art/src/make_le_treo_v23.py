"""Đồ cho việc phụ bà con treo đồ lễ (Treo.cs): cái thang, thùng đồ đang mở của từng lễ, một bà cụ mặc áo tím.
Thang, thùng: LimeZu Modern Exteriors (bản đã mua, F:/modernexteriors-win). Đồ thò ra khỏi thùng: lấy đúng món trong art/final/fest.
python -X utf8 art/src/make_le_treo_v23.py"""
import colorsys
from pathlib import Path
from PIL import Image
R=Path('F:/game/art/final'); F=R/'fest'; M=Path('F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16')
def lz(d,n): im=Image.open(M/d/n).convert('RGBA'); return im.crop(im.getbbox())
def bo_bong(im): # bỏ bóng mờ dính theo hình, game tự lo
    px=im.load()
    for y in range(im.height):
        for x in range(im.width):
            if px[x,y][3]<250: px[x,y]=(0,0,0,0)
    return im.crop(im.getbbox())
def le(n): im=Image.open(F/(n+'.png')).convert('RGBA'); return bo_bong(im.crop(im.getbbox()))

# ---- thang ----
t=bo_bong(lz('4_Generic_Building_Singles_16x16','ME_Singles_Generic_Building_16x16_Condo_8_Fire_Escape_Ladder_1.png')); t.save(F/'treo-thang.png'); print('thang',t.size)

# ---- thùng: hộp mở, đồ đứng trong lòng hộp, thành trước che chân món đồ ----
hop=bo_bong(lz('6_Garage_Sales_Singles_16x16','ME_Singles_Garage_Sales_16x16_Box_3.png')); W,H=hop.size; print('hop',hop.size)
MIENG=13 # từ hàng này trở xuống là thành trước của cái hộp
def thung(key,mon): # mon: (hình, lệch ngang, nhô lên mấy điểm)
    S=Image.new('RGBA',(W+14,H+22),(0,0,0,0)); ox,oy=7,22; S.alpha_composite(hop,(ox,oy))
    for n,dx,nho in mon:
        im=le(n); cao=min(im.height,nho); im=im.crop((0,0,im.width,cao)); S.alpha_composite(im,(ox+W//2+dx-im.width//2,oy+MIENG-cao))
    S.alpha_composite(hop.crop((0,MIENG,W,H)),(ox,oy+MIENG)); S=S.crop(S.getbbox()); S.save(F/f'treo-thung-{key}.png'); print(key,S.size)
thung('tet',[('tet-doi-r',-5,22),('lantern-red',4,16)])
thung('tt',[('star-yellow',-3,20),('lantern-red',6,13)])
thung('hw',[('hw-ghost',-4,18),('hw-pumpkin',5,11)])
thung('xm',[('xm-wreath',-4,17),('xm-gifts',5,12)])

# ---- con ma treo tường: hw-ghost bỏ cái bóng dưới đất ----
g=Image.open(F/'hw-ghost.png').convert('RGBA'); trong=[y for y in range(g.height) if not any(g.getpixel((x,y))[3] for x in range(g.width))]; y=min(t for t in trong if t>10); g=g.crop((0,0,g.width,y)); g=g.crop(g.getbbox()); g.save(F/'hw-ma.png'); print('ma',g.size)

# ---- bà cụ: người mặc áo bông xanh có sẵn, nhuộm áo qua màu tím ----
D=R/'anim/ped-ba-idle-down'; D.mkdir(exist_ok=True)
for i in range(6):
    im=Image.open(R/f'anim/ped-coba-idle-down/f{i}.png').convert('RGBA'); px=im.load()
    for y in range(im.height):
        for x in range(im.width):
            r,g,b,a=px[x,y]
            if a<10: continue
            h,s,v=colorsys.rgb_to_hsv(r/255,g/255,b/255)
            if .2<h<.48 and s>.18: r,g,b=colorsys.hsv_to_rgb(.80,s*.8,min(1,v*1.02)); px[x,y]=(int(r*255),int(g*255),int(b*255),a)
    im.save(D/f'f{i}.png')
print('ba xong')

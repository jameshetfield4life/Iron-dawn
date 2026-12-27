#!/usr/bin/env python3
"""1939 bayraklari -> Assets/Resources/Flags/<TAG>.bytes (PNG).
Tarihsel olanlar burada cizilir; degismeyen amblemliler Tools/flag_svg (flag-icons, MIT) dosyalarindan alinir."""
import math, os, sys, io
from PIL import Image, ImageDraw
W,H,S=192,128,4
w,h=W*S,H*S

def new(c): im=Image.new('RGB',(w,h),c); return im,ImageDraw.Draw(im)
def hs(cols,weights=None):
    weights=weights or [1]*len(cols); im,d=new(cols[0]); y=0; t=sum(weights)
    for c,k in zip(cols,weights): d.rectangle([0,y,w,y+h*k/t],fill=c); y+=h*k/t
    return im,d
def vs(cols,weights=None):
    weights=weights or [1]*len(cols); im,d=new(cols[0]); x=0; t=sum(weights)
    for c,k in zip(cols,weights): d.rectangle([x,0,x+w*k/t,h],fill=c); x+=w*k/t
    return im,d
def P(pts): return [(x*w,y*h) for x,y in pts]
def disc(d,x,y,r,c): d.ellipse([x*w-r*h,y*h-r*h,x*w+r*h,y*h+r*h],fill=c)
def star(d,x,y,r,c,n=5,inner=0.382,rot=-90):
    pts=[]
    for k in range(n*2):
        a=math.radians(rot+k*180/n); rr=r*h*(1 if k%2==0 else inner)
        pts.append((x*w+rr*math.cos(a),y*h+rr*math.sin(a)))
    d.polygon(pts,fill=c)
def crescent(d,x,y,r,c,bg,off=0.28,inner=0.8):
    disc(d,x,y,r,c); disc(d,x+off*r*h/w,y,r*inner,bg)
def nordic(bg,c1,c2=None,cx=0.36,t=0.16):
    im,d=new(bg)
    def cross(tt,c): d.rectangle([cx*w-tt*h/2,0,cx*w+tt*h/2,h],fill=c); d.rectangle([0,h/2-tt*h/2,w,h/2+tt*h/2],fill=c)
    cross(t*(1.9 if c2 else 1),c1)
    if c2: cross(t*0.85,c2)
    return im,d
def union_jack(W2,H2):
    im=Image.new('RGB',(W2,H2),'#012169'); d=ImageDraw.Draw(im)
    for a,b in (((0,0),(W2,H2)),((W2,0),(0,H2))):
        d.line([a,b],fill='white',width=int(H2*0.2)); d.line([a,b],fill='#c8102e',width=int(H2*0.08))
    d.rectangle([W2*0.5-H2*0.17,0,W2*0.5+H2*0.17,H2],fill='white'); d.rectangle([0,H2*0.33,W2,H2*0.67],fill='white')
    d.rectangle([W2*0.5-H2*0.1,0,W2*0.5+H2*0.1,H2],fill='#c8102e'); d.rectangle([0,H2*0.4,W2,H2*0.6],fill='#c8102e')
    return im

HERE=os.path.dirname(os.path.abspath(__file__))
def svg(tag):
    import cairosvg
    png=cairosvg.svg2png(url=os.path.join(HERE,'flag_svg',tag+'.svg'),output_width=w,output_height=w*3//4)
    im=Image.open(io.BytesIO(png)).convert('RGB'); top=(im.height-h)//2
    return im.crop((0,top,w,top+h))

def ger():
    """1935-1945 devlet bayragi (tarihsel): kirmizi zemin, beyaz daire, 45 derece dondurulmus siyah gamali hac."""
    im,d=new('#c8102e'); disc(d,0.5,0.5,0.375,'#ffffff')
    u=h*0.1; cx,cy=w/2,h/2; a=math.radians(45); ca,sa=math.cos(a),math.sin(a)
    def rect(x0,y0,x1,y1): d.polygon([(cx+(x*ca-y*sa)*u,cy+(x*sa+y*ca)*u) for x,y in ((x0,y0),(x1,y0),(x1,y1),(x0,y1))],fill='#111111')
    rect(-0.5,-2.5,0.5,2.5); rect(-2.5,-0.5,2.5,0.5)
    rect(0.5,-2.5,2.5,-1.5); rect(1.5,0.5,2.5,2.5); rect(-2.5,1.5,-0.5,2.5); rect(-2.5,-2.5,-1.5,-0.5)
    return im

def alb():
    """1928-1939 Arnavut Kralligi: kartalin ustunde Iskender Bey migferi."""
    im=svg('ALB'); eagle=im.resize((int(w*0.86),int(h*0.86)),Image.LANCZOS)
    red=im.getpixel((4,4)); out=Image.new('RGB',(w,h),red); out.paste(eagle,((w-eagle.width)//2,h-eagle.height-int(h*0.01)))
    d=ImageDraw.Draw(out); g='#e9b824'; cx=w*0.5; y=h*0.175
    d.pieslice([cx-h*0.085,y-h*0.085,cx+h*0.085,y+h*0.085],180,360,fill=g)
    d.rectangle([cx-h*0.095,y-h*0.008,cx+h*0.095,y+h*0.022],fill=g)
    d.polygon([(cx-h*0.012,y-h*0.08),(cx,y-h*0.15),(cx+h*0.012,y-h*0.08)],fill=g)
    for s_ in (-1,1): d.line([(cx+s_*h*0.01,y-h*0.11),(cx+s_*h*0.07,y-h*0.14),(cx+s_*h*0.085,y-h*0.09)],fill=g,width=int(h*0.018))
    return out

def make(tag):
    if tag=='GER': return ger()
    if tag=='ALB': return alb()
    if tag in ('MEX','BRA','ARG','SAU','ECU','PAR','URU'): return svg(tag)
    if tag=='SOV':
        im,d=new('#cc0000'); g='#ffd700'
        star(d,0.17,0.14,0.08,g)
        d.arc([0.08*w,0.2*h,0.28*w,0.5*h],-70,150,fill=g,width=int(h*0.035))
        d.line(P([(0.09,0.5),(0.14,0.42)]),fill=g,width=int(h*0.045))
        d.line(P([(0.13,0.28),(0.25,0.48)]),fill=g,width=int(h*0.035))
        d.line(P([(0.11,0.31),(0.16,0.24)]),fill=g,width=int(h*0.07))
        return im
    if tag=='ENG': return union_jack(w,h)
    if tag=='FRA': return vs(['#0055a4','#ffffff','#ef4135'])[0]
    if tag=='ITA':
        im,d=vs(['#009246','#ffffff','#ce2b37'])
        d.polygon(P([(0.44,0.34),(0.56,0.34),(0.56,0.58),(0.5,0.68),(0.44,0.58)]),fill='#1a4fa0')
        d.polygon(P([(0.452,0.355),(0.548,0.355),(0.548,0.575),(0.5,0.655),(0.452,0.575)]),fill='#c8102e')
        d.rectangle([0.49*w,0.355*h,0.51*w,0.65*h],fill='white'); d.rectangle([0.452*w,0.46*h,0.548*w,0.49*h],fill='white')
        return im
    if tag=='TUR':
        im,d=new('#e30a17'); crescent(d,0.36,0.5,0.25,'#ffffff','#e30a17',0.27,0.8); star(d,0.56,0.5,0.125,'#ffffff',rot=180)
        return im
    if tag=='POL': return hs(['#ffffff','#dc143c'])[0]
    if tag=='SPA':
        im,d=hs(['#aa151b','#f1bf00','#aa151b'],[1,2,1]); d.ellipse([0.24*w,0.36*h,0.36*w,0.64*h],fill='#aa151b',outline='#222222',width=S*2); return im
    if tag=='POR':
        im,d=vs(['#006600','#ff0000'],[2,3]); disc(d,0.4,0.5,0.22,'#f7d117'); disc(d,0.4,0.5,0.15,'#c8102e'); disc(d,0.4,0.5,0.09,'#ffffff'); return im
    if tag=='IRE': return vs(['#169b62','#ffffff','#ff883e'])[0]
    if tag=='SWE': return nordic('#006aa7','#fecc00',t=0.2)[0]
    if tag=='NOR': return nordic('#ba0c2f','#ffffff','#00205b')[0]
    if tag=='DEN': return nordic('#c8102e','#ffffff')[0]
    if tag=='FIN': return nordic('#ffffff','#002f6c',t=0.24)[0]
    if tag=='NED': return hs(['#ae1c28','#ffffff','#21468b'])[0]
    if tag=='BEL': return vs(['#111111','#fdda24','#ef3340'])[0]
    if tag=='SWI':
        im,d=new('#d52b1e'); d.rectangle([w/2-h*0.1,h*0.18,w/2+h*0.1,h*0.82],fill='white'); d.rectangle([w/2-h*0.32,h*0.4,w/2+h*0.32,h*0.6],fill='white'); return im
    if tag=='EST': return hs(['#0072ce','#111111','#ffffff'])[0]
    if tag=='LAT': return hs(['#9e3039','#ffffff','#9e3039'],[2,1,2])[0]
    if tag=='LIT': return hs(['#fdb913','#006a44','#c1272d'])[0]
    if tag=='CZE':
        im,d=hs(['#ffffff','#d7141a']); d.polygon(P([(0,0),(0.5,0.5),(0,1)]),fill='#11457e'); return im
    if tag=='SLO':
        im,d=hs(['#ffffff','#0b4ea2','#ee1c25'])
        d.polygon(P([(0.22,0.25),(0.42,0.25),(0.42,0.6),(0.32,0.78),(0.22,0.6)]),fill='#ee1c25',outline='white')
        d.rectangle([0.31*w,0.3*h,0.33*w,0.66*h],fill='white'); d.rectangle([0.27*w,0.37*h,0.37*w,0.40*h],fill='white'); d.rectangle([0.255*w,0.47*h,0.385*w,0.50*h],fill='white')
        return im
    if tag=='HUN': return hs(['#cd2a3e','#ffffff','#436f4d'])[0]
    if tag=='ROM': return vs(['#002b7f','#fcd116','#ce1126'])[0]
    if tag=='YUG': return hs(['#0c4076','#ffffff','#de0000'])[0]
    if tag=='BUL': return hs(['#ffffff','#00966e','#d62612'])[0]
    if tag=='GRE':
        im,d=hs(['#0d5eaf','#ffffff']*4+['#0d5eaf']); c=h*5/9
        d.rectangle([0,0,c,c],fill='#0d5eaf'); d.rectangle([c*0.4,0,c*0.6,c],fill='white'); d.rectangle([0,c*0.4,c,c*0.6],fill='white'); return im
    if tag=='EGY':
        im,d=new('#0b7a3b'); crescent(d,0.48,0.5,0.3,'#ffffff','#0b7a3b',0.4,0.82)
        for x,y in ((0.54,0.36),(0.6,0.5),(0.54,0.64)): star(d,x,y,0.065,'#ffffff')
        return im
    if tag=='IRQ':
        im,d=hs(['#111111','#ffffff','#007a3d']); d.polygon(P([(0,0),(0.27,0.27),(0.27,0.73),(0,1)]),fill='#ce1126')
        for y in (0.4,0.6): star(d,0.12,y,0.07,'#ffffff',n=7,inner=0.5)
        return im
    if tag=='IRN':
        im,d=hs(['#239f40','#ffffff','#da0000']); disc(d,0.5,0.5,0.12,'#e0a82e'); disc(d,0.5,0.5,0.07,'#b07818'); return im
    if tag=='SAU':
        im,d=new('#14703c')
        for k in range(9): d.arc([(0.2+k*0.067)*w,0.3*h,(0.28+k*0.067)*w,0.48*h],0,250,fill='white',width=S*3)
        d.line(P([(0.25,0.68),(0.72,0.68)]),fill='white',width=S*3); d.polygon(P([(0.72,0.64),(0.8,0.68),(0.72,0.72)]),fill='white'); return im
    if tag=='USA':
        im,d=hs(['#b22234','#ffffff']*6+['#b22234']); d.rectangle([0,0,w*0.42,h*7/13],fill='#3c3b6e')
        for r in range(5):
            for c in range(6 if r%2==0 else 5):
                star(d,0.035+c*0.07+(0.035 if r%2 else 0),0.06+r*0.105,0.028,'#ffffff')
        return im
    if tag=='JAP':
        im,d=new('#ffffff'); disc(d,0.5,0.5,0.3,'#bc002d'); return im
    if tag=='CHI':
        im,d=new('#e0001a'); d.rectangle([0,0,w/2,h/2],fill='#000095'); star(d,0.25,0.25,0.2,'#ffffff',n=12,inner=0.55); disc(d,0.25,0.25,0.11,'#000095'); disc(d,0.25,0.25,0.095,'#ffffff'); return im
    if tag=='MAN':
        im,d=new('#ffd84d')
        for k,c in enumerate(['#e8332a','#2a57a8','#ffffff','#111111']): d.rectangle([0,h*k/8,w/2,h*(k+1)/8],fill=c)
        return im
    if tag=='MON':
        im,d=vs(['#c4272f','#015197','#c4272f']); g='#f9cf02'
        star(d,0.167,0.18,0.07,g); d.polygon(P([(0.12,0.34),(0.167,0.27),(0.213,0.34)]),fill=g); disc(d,0.167,0.43,0.06,g)
        for y in (0.52,0.77): d.rectangle([0.11*w,y*h,0.223*w,(y+0.05)*h],fill=g)
        d.ellipse([0.137*w,0.59*h,0.197*w,0.75*h],fill=g); return im
    if tag=='CAN':   # 1921-1957 Red Ensign
        im,d=new('#c8102e'); im.paste(union_jack(w//2,h//2),(0,0))
        d.polygon(P([(0.67,0.42),(0.85,0.42),(0.85,0.68),(0.76,0.82),(0.67,0.68)]),fill='#ffffff')
        d.rectangle([0.69*w,0.45*h,0.83*w,0.55*h],fill='#c8102e'); star(d,0.76,0.66,0.09,'#2e7d32',n=7,inner=0.55); return im
    if tag=='MEX':
        im,d=vs(['#006847','#ffffff','#ce1126']); disc(d,0.5,0.52,0.13,'#8a5a2b'); d.arc([0.41*w,0.34*h,0.59*w,0.72*h],10,170,fill='#2e6b30',width=S*4); return im
    if tag=='AFG':
        im,d=vs(['#111111','#c8102e','#007a36']); d.ellipse([0.42*w,0.38*h,0.58*w,0.62*h],outline='white',width=S*3); d.rectangle([0.47*w,0.46*h,0.53*w,0.58*h],fill='white'); return im
    if tag=='BRA':
        im,d=new('#009c3b'); d.polygon(P([(0.08,0.5),(0.5,0.08),(0.92,0.5),(0.5,0.92)]),fill='#ffdf00'); disc(d,0.5,0.5,0.22,'#002776'); d.arc([0.36*w,0.44*h,0.66*w,0.8*h],210,320,fill='white',width=S*3); return im
    if tag=='ARG':
        im,d=hs(['#74acdf','#ffffff','#74acdf']); disc(d,0.5,0.5,0.11,'#f6b40e'); return im
    if tag=='CHL':
        im,d=hs(['#ffffff','#d52b1e']); d.rectangle([0,0,h*0.5,h*0.5],fill='#0039a6'); star(d,0.167,0.25,0.15,'#ffffff'); return im
    if tag=='PER': return vs(['#d91023','#ffffff','#d91023'])[0]
    if tag=='COL': return hs(['#fcd116','#003893','#ce1126'],[2,1,1])[0]
    if tag=='VEN':
        im,d=hs(['#ffcc00','#00247d','#cf142b'])
        for k in range(7): a=math.radians(200+k*23.3); star(d,0.5+0.19*math.cos(a)*h/w,0.62+0.19*math.sin(a),0.035,'#ffffff')
        return im
    if tag=='BOL': return hs(['#d52b1e','#f9e300','#007934'])[0]
    if tag=='PAR':
        im,d=hs(['#d52b1e','#ffffff','#0038a8']); disc(d,0.5,0.5,0.12,'#2e7d32'); disc(d,0.5,0.5,0.09,'#ffffff'); star(d,0.5,0.5,0.06,'#f6c700'); return im
    if tag=='URU':
        im,d=new('#ffffff')
        for k in (1,3,5,7): d.rectangle([0,h*k/9,w,h*(k+1)/9],fill='#0038a8')
        d.rectangle([0,0,h*5/9,h*5/9],fill='white'); disc(d,0.185,0.278,0.16,'#f6b40e'); return im
    if tag=='ECU':
        im,d=hs(['#ffdd00','#034ea2','#ed1c24'],[2,1,1]); disc(d,0.5,0.5,0.13,'#7a5a2b'); return im
    if tag=='CUB':
        im,d=hs(['#002a8f','#ffffff','#002a8f','#ffffff','#002a8f']); d.polygon(P([(0,0),(0.43,0.5),(0,1)]),fill='#cf142b'); star(d,0.14,0.5,0.13,'#ffffff'); return im
    if tag=='HAI': return hs(['#00209f','#d21034'])[0]
    if tag=='CEN':
        im,d=hs(['#0047ab','#ffffff','#0047ab']); d.polygon(P([(0.5,0.38),(0.57,0.6),(0.43,0.6)]),fill='#d4a017'); return im
    if tag=='LIB':
        im,d=new('#bf0a30')
        for k in (1,3,5,7,9): d.rectangle([0,h*k/11,w,h*(k+1)/11],fill='white')
        d.rectangle([0,0,h*5/11,h*5/11],fill='#002868'); star(d,0.15,0.23,0.14,'#ffffff'); return im
    if tag=='SAF':
        im,d=hs(['#ff7518','#ffffff','#00308f']); d.rectangle([0.43*w,0.4*h,0.48*w,0.6*h],fill='#c8102e'); d.rectangle([0.48*w,0.4*h,0.53*w,0.6*h],fill='#007a3d'); d.rectangle([0.53*w,0.4*h,0.58*w,0.6*h],fill='#111111'); return im
    if tag in ('AST','NZL'):
        im,d=new('#012169'); im.paste(union_jack(w//2,h//2),(0,0))
        if tag=='AST':
            star(d,0.25,0.76,0.15,'#ffffff',n=7,inner=0.45)
            for x,y in ((0.75,0.17),(0.62,0.44),(0.87,0.38),(0.75,0.82)): star(d,x,y,0.075,'#ffffff',n=7,inner=0.45)
        else:
            for x,y in ((0.74,0.2),(0.63,0.47),(0.85,0.43),(0.74,0.8)): star(d,x,y,0.085,'#ffffff'); star(d,x,y,0.055,'#c8102e')
        return im
    if tag=='SIA':
        return hs(['#a51931','#f4f5f8','#2d2a4a','#f4f5f8','#a51931'],[1,1,2,1,1])[0]
    if tag=='YEM':
        im,d=new('#c8102e'); d.rectangle([0.3*w,0.7*h,0.7*w,0.74*h],fill='white')
        for x,y in ((0.5,0.25),(0.33,0.4),(0.67,0.4),(0.38,0.6),(0.62,0.6)): star(d,x,y,0.07,'#ffffff')
        return im
    raise SystemExit('bayrak yok: '+tag)

TAGS="GER SOV ENG FRA ITA TUR POL SPA POR IRE SWE NOR DEN NED BEL SWI FIN EST LAT LIT CZE SLO HUN ROM YUG BUL GRE ALB EGY IRQ IRN SAU USA JAP CHI MAN MON CAN MEX AFG BRA ARG CHL PER COL VEN BOL PAR URU ECU CUB HAI CEN LIB SAF AST NZL SIA YEM".split()
out=sys.argv[1]; os.makedirs(out,exist_ok=True)
sheet=Image.new('RGB',(8*(W+8),((len(TAGS)+7)//8)*(H+22)),'#333333'); sd=ImageDraw.Draw(sheet)
for i,t in enumerate(TAGS):
    im=make(t).resize((W,H),Image.LANCZOS); im.save(os.path.join(out,t+'.bytes'),'PNG')
    x,y=(i%8)*(W+8),(i//8)*(H+22); sheet.paste(im,(x,y)); sd.text((x+4,y+H+4),t,fill='white')
if os.environ.get('PREVIEW'): sheet.save(os.environ['PREVIEW'])
print(len(TAGS),'bayrak')

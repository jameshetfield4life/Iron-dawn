#!/usr/bin/env python3
"""Arayuz ikonlari (beyaz, seffaf zemin) -> Assets/Resources/Icons/<ad>.bytes (PNG)"""
import math, os, sys
from PIL import Image, ImageDraw
S=384; OUT=96; W=(255,255,255,255); Z=(0,0,0,0)
def P(p): return [(x*S,y*S) for x,y in p]
def icon(name):
    im=Image.new('RGBA',(S,S),Z); d=ImageDraw.Draw(im)
    R=lambda a,b,c,e,f=W: d.rectangle([a*S,b*S,c*S,e*S],fill=f)
    E=lambda x,y,r,f=W: d.ellipse([(x-r)*S,(y-r)*S,(x+r)*S,(y+r)*S],fill=f)
    L=lambda pts,wd,f=W: d.line(P(pts),fill=f,width=int(wd*S),joint='curve')
    G=lambda pts,f=W: d.polygon(P(pts),fill=f)
    def star(x,y,r):
        G([(x+(r if k%2==0 else r*0.42)*math.cos(math.radians(-90+k*36)), y+(r if k%2==0 else r*0.42)*math.sin(math.radians(-90+k*36))) for k in range(10)])
    if name=='focus': E(.5,.5,.42); E(.5,.5,.32,Z); E(.5,.5,.2); E(.5,.5,.1,Z); E(.5,.5,.045)
    elif name=='prod': G([(.1,.88),(.1,.45),(.36,.6),(.36,.45),(.62,.6),(.62,.45),(.9,.6),(.9,.88)]); R(.68,.14,.82,.6); [R(.2+k*.22,.68,.32+k*.22,.78,Z) for k in range(3)]
    elif name=='diplo':
        E(.5,.5,.42); E(.5,.5,.35,Z); d.ellipse([.32*S,.1*S,.68*S,.9*S],outline=W,width=int(.055*S)); L([(.1,.5),(.9,.5)],.055); L([(.5,.1),(.5,.9)],.055); L([(.18,.28),(.82,.28)],.045); L([(.18,.72),(.82,.72)],.045)
    elif name=='decision': R(.22,.1,.78,.9); [R(.32,.24+k*.18,.68,.31+k*.18,Z) for k in range(3)]; E(.66,.76,.09,Z); E(.66,.76,.055)
    elif name=='map': G([(.08,.22),(.36,.12),(.36,.78),(.08,.88)]); G([(.4,.12),(.6,.22),(.6,.88),(.4,.78)]); G([(.64,.22),(.92,.12),(.92,.78),(.64,.88)])
    elif name=='menu': [R(.14,.2+k*.24,.86,.32+k*.24) for k in range(3)]
    elif name=='pp': star(.5,.52,.46)
    elif name=='stab': R(.46,.12,.54,.84); R(.26,.82,.74,.9); L([(.16,.26),(.84,.26)],.07); [(L([(x,.26),(x-.12,.54)],.03),L([(x,.26),(x+.12,.54)],.03),d.pieslice([(x-.14)*S,.4*S,(x+.14)*S,.68*S],0,180,fill=W)) for x in (.19,.81)]
    elif name=='war': [(L([(a,.14),(b,.86)],.085),L([(b-.13*s,.64),(b+.1*s,.78)],.06)) for a,b,s in ((.16,.82,1),(.84,.18,-1))]
    elif name=='man': E(.5,.27,.17); d.pieslice([.18*S,.48*S,.82*S,1.2*S],180,360,fill=W)
    elif name=='div': G([(.14,.12),(.86,.12),(.84,.56),(.5,.92),(.16,.56)]); star(.5,.42,.2) if False else None; G([(.5,.24),(.56,.4),(.72,.4),(.59,.5),(.64,.66),(.5,.56),(.36,.66),(.41,.5),(.28,.4),(.44,.4)],Z)
    elif name=='play': G([(.24,.12),(.86,.5),(.24,.88)])
    elif name=='pause': R(.22,.14,.42,.86); R(.58,.14,.78,.86)
    elif name=='plus': R(.42,.14,.58,.86); R(.14,.42,.86,.58)
    elif name=='minus': R(.14,.42,.86,.58)
    elif name=='close': L([(.2,.2),(.8,.8)],.13); L([(.8,.2),(.2,.8)],.13)
    elif name=='sound': R(.1,.36,.28,.64); G([(.28,.36),(.52,.14),(.52,.86),(.28,.64)]); [d.arc([(.5-r)*S,(.5-r)*S,(.5+r)*S,(.5+r)*S],-45,45,fill=W,width=int(.065*S)) for r in (.2,.34)]
    elif name=='music': E(.3,.76,.14); E(.74,.68,.14); L([(.41,.76),(.41,.2)],.06); L([(.85,.68),(.85,.12)],.06); G([(.38,.2),(.88,.1),(.88,.24),(.38,.34)])
    return im.resize((OUT,OUT),Image.LANCZOS)
NAMES="focus prod diplo decision map menu pp stab war man div play pause plus minus close sound music".split()
out=sys.argv[1]; os.makedirs(out,exist_ok=True)
for n in NAMES: icon(n).save(os.path.join(out,n+'.bytes'),'PNG')
if os.environ.get('PREVIEW'):
    s=Image.new('RGBA',(9*110,2*110),(30,35,42,255))
    for i,n in enumerate(NAMES): s.alpha_composite(icon(n),((i%9)*110+7,(i//9)*110+7))
    s.save(os.environ['PREVIEW'])

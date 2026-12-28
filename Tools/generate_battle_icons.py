#!/usr/bin/env python3
"""Savas balonu: halka (renklendirilir) ve capraz tufek simgesi. Cikti: Resources/Icons/*.bytes (PNG)."""
import io, os
from PIL import Image, ImageDraw
out=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','Resources','Icons')
S=512
def save(img,name): img.resize((128,128),Image.LANCZOS).save(os.path.join(out,name+'.bytes'),'PNG')
def disc(d,r,fill): d.ellipse((S/2-r,S/2-r,S/2+r,S/2+r),fill=fill)
ring=Image.new('RGBA',(S,S),(0,0,0,0)); d=ImageDraw.Draw(ring)
disc(d,252,(255,255,255,255)); disc(d,200,(0,0,0,0)); save(ring,'b_ring')
core=Image.new('RGBA',(S,S),(0,0,0,0)); d=ImageDraw.Draw(core)
disc(d,256,(14,14,16,255)); disc(d,232,(0,0,0,0)); disc(d,212,(30,32,36,245)); save(core,'b_core')
def rifle(flip):
    im=Image.new('RGBA',(S,S),(0,0,0,0)); d=ImageDraw.Draw(im); y=S/2
    d.polygon([(70,y-14),(150,y-20),(200,y-2),(200,y+22),(150,y+26),(80,y+44)],fill=(168,118,70,255))   # dipcik
    d.rectangle((200,y-10,360,y+16),fill=(150,104,62,255))
    d.rectangle((190,y-20,420,y-6),fill=(205,208,214,255))     # namlu
    d.polygon([(420,y-20),(470,y-13),(420,y-6)],fill=(235,238,242,255))  # sungu
    d.rectangle((228,y+14,250,y+42),fill=(205,208,214,255))
    im=im.rotate(40,resample=Image.BICUBIC)
    return im.transpose(Image.FLIP_LEFT_RIGHT) if flip else im
x=Image.new('RGBA',(S,S),(0,0,0,0))
x.alpha_composite(rifle(False)); x.alpha_composite(rifle(True)); save(x,'b_cross')

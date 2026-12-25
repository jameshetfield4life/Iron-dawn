#!/usr/bin/env python3
"""Sentezlenmis ses efektleri ve muzik -> Assets/Resources/Audio/*.wav"""
import math, os, random, struct, sys, wave
R=22050
random.seed(7)
def save(path,data):
    peak=max(1e-9,max(abs(x) for x in data)); k=min(1.0,0.9/peak) if peak>0.9 else 1.0
    with wave.open(path,'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(R)
        w.writeframes(b''.join(struct.pack('<h',int(max(-1,min(1,x*k))*32767)) for x in data))
def buf(sec): return [0.0]*int(sec*R)
def tone(b,t0,dur,f,vol,harm=((1,1.0),),att=0.01,rel=0.1,slide=0.0,vib=0.0):
    i0=int(t0*R); n=int(dur*R); ph=0.0
    for i in range(n):
        if i0+i>=len(b): break
        t=i/R; env=min(1.0,t/att)*min(1.0,(dur-t)/rel)
        ph+=2*math.pi*f*(1+slide*t/dur+vib*math.sin(2*math.pi*5*t))/R
        b[i0+i]+=vol*env*sum(a*math.sin(ph*h) for h,a in harm)
def noise(b,t0,dur,vol,decay,lp):
    i0=int(t0*R); y=0.0
    for i in range(int(dur*R)):
        if i0+i>=len(b): break
        y+=lp*(random.uniform(-1,1)-y)
        b[i0+i]+=vol*y*math.exp(-i/R*decay)
BRASS=((1,1.0),(2,0.5),(3,0.32),(4,0.18),(5,0.1))
def midi(n): return 440*2**((n-69)/12)
def drum(b,t,vol=0.5):
    tone(b,t,0.28,78,vol,att=0.002,rel=0.2,slide=-0.45); noise(b,t,0.12,vol*0.5,35,0.25)
def snare(b,t,vol=0.2): noise(b,t,0.14,vol,28,0.7)

out=sys.argv[1]; os.makedirs(out,exist_ok=True)
b=buf(0.07); tone(b,0,0.06,900,0.35,att=0.001,rel=0.05,slide=-0.4); noise(b,0,0.03,0.25,150,0.6); save(out+'/click.wav',b)
b=buf(0.5); tone(b,0,0.2,midi(76),0.3,((1,1),(2,0.2)),rel=0.15); tone(b,0.13,0.35,midi(83),0.3,((1,1),(2,0.2)),rel=0.3); save(out+'/notify.wav',b)
b=buf(1.2)
for t,v in ((0,0.9),(0.19,0.5),(0.33,0.7),(0.62,0.45)): noise(b,t,0.55,v,9,0.12); noise(b,t,0.05,v*0.6,60,0.9)
save(out+'/battle.wav',b)
b=buf(0.6)
for k in range(4): noise(b,k*0.13,0.09,0.5,45,0.18)
save(out+'/move.wav',b)
b=buf(2.6)
for t,n,d in ((0,50,0.45),(0.5,50,0.2),(0.75,57,1.6)):
    for m in (n,n-12,n+7): tone(b,t,d,midi(m),0.16,BRASS,att=0.05,rel=0.25,vib=0.003)
for k in range(10): drum(b,k*0.25,0.45)
save(out+'/war.wav',b)
b=buf(2.6)
for t,ns,d in ((0,(60,64,67),0.3),(0.32,(60,64,67),0.3),(0.64,(65,69,72),0.4),(1.08,(67,72,76),1.4)):
    for n in ns: tone(b,t,d,midi(n),0.14,BRASS,att=0.03,rel=0.2,vib=0.003)
    drum(b,t,0.4)
save(out+'/victory.wav',b)
# muzik: re minor agir mars, 32 olcu dongu (~64 sn)
BEAT=0.5; chords=[(50,53,57),(50,53,57),(46,50,53),(48,52,55),(50,53,57),(43,46,50),(45,49,52),(45,49,52)]
melody=[[62,0,65,69],[67,65,64,62],[65,0,62,65],[64,0,67,64],[69,0,70,69],[67,0,65,62],[64,65,64,61],[57,0,0,0]]
total=4*4*len(chords)*BEAT/2*2; b=buf(total)
for rep in range(int(total/(len(chords)*4*BEAT))):
    for bi,ch in enumerate(chords):
        t0=(rep*len(chords)+bi)*4*BEAT
        for n in ch: tone(b,t0,4*BEAT,midi(n),0.05,((1,1),(2,0.35),(3,0.15)),att=0.5,rel=0.6,vib=0.004)
        tone(b,t0,2*BEAT,midi(ch[0]-12),0.11,((1,1),(2,0.5)),att=0.03,rel=0.3); tone(b,t0+2*BEAT,2*BEAT,midi(ch[2]-24),0.11,((1,1),(2,0.5)),att=0.03,rel=0.3)
        drum(b,t0,0.22); drum(b,t0+2*BEAT,0.16)
        for s in (1,3,3.5): snare(b,t0+s*BEAT,0.07)
        if rep%2==1 or bi>=4:
            for k,n in enumerate(melody[bi]):
                if n: tone(b,t0+k*BEAT,BEAT*(2 if k<3 and melody[bi][k+1]==0 else 1),midi(n),0.07,BRASS,att=0.06,rel=0.15,vib=0.004)
save(out+'/music.wav',b)
print('ses tamam', len(b)/R,'sn')

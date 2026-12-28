#!/usr/bin/env python3
"""Iron Dawn low-poly model ureticisi. Cikti: Assets/Resources/Models/<ad>.bytes
Format: 'IDM1', int vcount, int icount, pos(f32x3), normal(f32x3), rgba(u8x4), index(i32). alpha=255 -> ulke rengi."""
import math, os, struct, sys

def sub(a,b): return (a[0]-b[0],a[1]-b[1],a[2]-b[2])
def add(a,b): return (a[0]+b[0],a[1]+b[1],a[2]+b[2])
def mul(a,s): return (a[0]*s,a[1]*s,a[2]*s)
def dot(a,b): return a[0]*b[0]+a[1]*b[1]+a[2]*b[2]
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def norm(a):
    l=math.sqrt(dot(a,a)) or 1.0; return (a[0]/l,a[1]/l,a[2]/l)

TINT=(255,255,255,255)
def T(shade=1.0): v=int(255*shade); return (v,v,v,255)
def C(h): return (int(h[0:2],16),int(h[2:4],16),int(h[4:6],16),0)

class M:
    def __init__(s): s.v=[]; s.n=[]; s.c=[]; s.i=[]
    def face(s, pts, col, center):
        """disbukey cokgen, duz golgeli; normal 'center'dan disari."""
        nrm=(0,0,0)
        for k in range(1,len(pts)-1):
            nrm=add(nrm,cross(sub(pts[k],pts[0]),sub(pts[k+1],pts[0])))
        if dot(nrm,nrm)<1e-12: return
        nrm=norm(nrm)
        mid=(sum(p[0] for p in pts)/len(pts),sum(p[1] for p in pts)/len(pts),sum(p[2] for p in pts)/len(pts))
        if dot(nrm,sub(mid,center))<0: pts=pts[::-1]; nrm=mul(nrm,-1)
        o=len(s.v)
        for p in pts: s.v.append(p); s.n.append(nrm); s.c.append(col)
        for k in range(1,len(pts)-1): s.i += [o,o+k,o+k+1]
    def loft(s, rings, col, caps=True):
        """esit nokta sayili halkalar arasinda yuzey (disbukey parcalar)."""
        for a,b in zip(rings,rings[1:]):
            allp=a+b; ctr=tuple(sum(p[k] for p in allp)/len(allp) for k in range(3))
            n=len(a)
            for k in range(n):
                q=[a[k],a[(k+1)%n],b[(k+1)%n],b[k]]
                u=[]
                for p in q:
                    if not u or max(abs(p[j]-u[-1][j]) for j in range(3))>1e-6: u.append(p)
                if len(u)>2: s.face(u,col,ctr)
        if caps and len(rings)>1:
            for r,o in ((rings[0],rings[1]),(rings[-1],rings[-2])):
                ctr=tuple(sum(p[k] for p in o)/len(o) for k in range(3))
                s.face(list(r),col,ctr)
    def cyl(s,p0,p1,r0,r1,col,seg=7,caps=True):
        ax=norm(sub(p1,p0))
        ref=(0,1,0) if abs(ax[1])<0.9 else (1,0,0)
        u=norm(cross(ax,ref)); w=cross(ax,u)
        def ring(p,r): return [add(p,add(mul(u,r*math.cos(2*math.pi*k/seg)),mul(w,r*math.sin(2*math.pi*k/seg)))) for k in range(seg)]
        s.loft([ring(p0,r0),ring(p1,r1)],col,caps)
    def box(s,c,size,col,yaw=0.0,pitch=0.0):
        hx,hy,hz=size[0]/2,size[1]/2,size[2]/2
        def tr(x,y,z):
            cp,sp=math.cos(math.radians(pitch)),math.sin(math.radians(pitch))
            y,z=y*cp-z*sp, y*sp+z*cp
            cy,sy=math.cos(math.radians(yaw)),math.sin(math.radians(yaw))
            x,z=x*cy+z*sy, -x*sy+z*cy
            return (c[0]+x,c[1]+y,c[2]+z)
        a=[tr(-hx,-hy,-hz),tr(hx,-hy,-hz),tr(hx,-hy,hz),tr(-hx,-hy,hz)]
        b=[tr(-hx,hy,-hz),tr(hx,hy,-hz),tr(hx,hy,hz),tr(-hx,hy,hz)]
        s.loft([a,b],col)
    def dome(s,c,rx,ry,rz,col,seg=10,steps=3):
        rings=[]
        for j in range(steps+1):
            a=(math.pi/2)*j/steps; f=math.cos(a) if j<steps else 0.02; y=c[1]+ry*math.sin(a)
            rings.append([(c[0]+rx*f*math.cos(2*math.pi*k/seg),y,c[2]+rz*f*math.sin(2*math.pi*k/seg)) for k in range(seg)])
        s.loft(rings,col)
    def gable(s,c,w,h,d,col):
        """c: cati tabani merkezi; sirt Z boyunca."""
        a=[(c[0]-w/2,c[1],c[2]-d/2),(c[0]+w/2,c[1],c[2]-d/2),(c[0],c[1]+h,c[2]-d/2)]
        b=[(p[0],p[1],p[2]+d) for p in a]
        s.loft([a,b],col)
    def save(s,path):
        with open(path,'wb') as f:
            f.write(b'IDM1'+struct.pack('<ii',len(s.v),len(s.i)))
            for p in s.v: f.write(struct.pack('<fff',*p))
            for p in s.n: f.write(struct.pack('<fff',*p))
            for c in s.c: f.write(bytes(c))
            f.write(struct.pack('<%di'%len(s.i),*s.i))

SKIN=C('d9a883'); BOOT=C('1d1a17'); LEATHER=C('4a3524'); GUN=C('2a2a2c'); WOOD=C('5a3a22'); STEEL=C('9aa0a6'); PACK=C('6b6446')

# ---- eklemli asker parcalari: her parca kendi eklem noktasinda (0,0,0) ----
UNI=T(1.0); UNI2=T(0.8)
def ring8(y,rx,rz,z=0.0): return [(rx*math.cos(2*math.pi*k/8+math.pi/8),y,z+rz*math.sin(2*math.pi*k/8+math.pi/8)) for k in range(8)]

def thigh():
    m=M()
    m.cyl((0,0.03,0),(0,-0.27,0),0.092,0.068,UNI2,8)
    return m

def shin():
    m=M()
    m.cyl((0,0.0,0),(0,-0.14,0),0.07,0.06,UNI2,8)
    m.cyl((0,-0.12,0),(0,-0.25,0),0.068,0.064,BOOT,8)
    m.box((0,-0.255,0.04),(0.125,0.085,0.21),BOOT)
    return m

def torso():
    """kalca eklemi (0,0,0)."""
    m=M()
    m.loft([ring8(-0.02,0.17,0.12),ring8(0.10,0.155,0.112),ring8(0.33,0.215,0.135,0.01),ring8(0.43,0.185,0.11,0.01)],UNI)
    m.loft([ring8(-0.14,0.19,0.14),ring8(-0.02,0.175,0.132),ring8(0.05,0.162,0.122)],T(0.9))
    m.loft([ring8(0.04,0.170,0.127),ring8(0.095,0.168,0.125)],LEATHER)
    m.box((0,0.068,0.126),(0.05,0.045,0.02),STEEL)
    for sx in (-0.095,0.095):
        m.box((sx,0.08,0.135),(0.085,0.08,0.05),LEATHER)
        m.box((sx,0.26,0.135),(0.028,0.28,0.012),LEATHER)
        m.box((sx*0.8,0.30,0.145),(0.072,0.055,0.02),UNI2)
    for sx in (-0.205,0.205): m.dome((sx,0.34,0.01),0.082,0.072,0.082,UNI,8,2)
    m.box((0,0.25,-0.185),(0.27,0.27,0.13),PACK)
    m.cyl((-0.17,0.41,-0.17),(0.17,0.41,-0.17),0.055,0.055,C('57513a'))
    m.cyl((0.14,-0.02,-0.13),(0.19,-0.02,-0.13),0.07,0.07,STEEL)
    m.cyl((0,0.42,0.01),(0,0.50,0.01),0.05,0.05,SKIN)
    return m

def head(kind):
    """boyun eklemi (0,0,0)."""
    m=M()
    def hr(y,r): return [(r*math.cos(2*math.pi*k/10),y,0.015+r*math.sin(2*math.pi*k/10)) for k in range(10)]
    m.loft([hr(0.02,0.062),hr(0.07,0.10),hr(0.15,0.102),hr(0.19,0.085)],SKIN)
    for sx in (-0.037,0.037): m.box((sx,0.125,0.115),(0.024,0.018,0.008),BOOT)
    m.box((0,0.092,0.12),(0.024,0.04,0.024),SKIN)
    def brim(y0,y1,r0,r1,col,front=None):
        a=[(r0*math.cos(2*math.pi*k/12),y0 if front is None or math.sin(2*math.pi*k/12)<0.3 else front,0.01+r0*1.05*math.sin(2*math.pi*k/12)) for k in range(12)]
        b=[(r1*math.cos(2*math.pi*k/12),y1,0.01+r1*1.05*math.sin(2*math.pi*k/12)) for k in range(12)]
        m.loft([a,b],col,False)
    if kind=='ger':
        h=C('3b413d'); m.dome((0,0.165,0.005),0.126,0.115,0.132,h,12,3); brim(0.095,0.172,0.162,0.127,h,0.155)
    elif kind=='brit':
        h=C('5c5a38'); m.cyl((0,0.165,0.01),(0,0.182,0.01),0.20,0.185,h,12); m.dome((0,0.175,0.01),0.118,0.085,0.122,h,12,3)
    elif kind=='sov':
        h=C('465232'); m.dome((0,0.15,0.008),0.132,0.135,0.14,h,12,3); brim(0.135,0.155,0.145,0.132,h); m.box((0,0.2,0.142),(0.038,0.038,0.012),C('b0302a'))
    elif kind=='usa':
        h=C('4b5034'); m.dome((0,0.15,0.01),0.138,0.128,0.148,h,12,3); brim(0.13,0.152,0.155,0.138,h)
        m.cyl((0,0.165,0.01),(0,0.178,0.01),0.142,0.14,C('5b5a3c'),12,False)
    elif kind=='fra':
        h=C('4c5340'); m.dome((0,0.165,0.01),0.12,0.11,0.127,h,12,3); brim(0.14,0.168,0.165,0.12,h)
        m.box((0,0.275,0.01),(0.028,0.035,0.17),h)
    elif kind=='ita':
        h=C('566052'); m.dome((0,0.155,0.008),0.132,0.13,0.14,h,12,3); brim(0.12,0.158,0.150,0.132,h)
    elif kind=='jap':
        h=C('6e6236'); m.dome((0,0.16,0.008),0.125,0.118,0.13,h,12,3); brim(0.145,0.163,0.140,0.126,h)
        m.box((0,0.205,0.133),(0.03,0.03,0.01),C('e0bc3c')); m.box((0,0.09,-0.095),(0.17,0.12,0.015),C('8a7a48'))
    elif kind=='tur':
        h=C('5d5540'); m.dome((0,0.158,0.008),0.125,0.12,0.132,h,12,3); brim(0.13,0.162,0.152,0.126,h,0.155)
    else:
        h=C('4a5238'); m.dome((0,0.158,0.008),0.128,0.118,0.134,h,12,3); brim(0.14,0.162,0.140,0.128,h)
    return m

def arms():
    """omuz hizasi (0,0,0): iki kol ve tufek; one dogru egilerek nisan alir."""
    m=M()
    for sx,elbow,hand in ((-1,(-0.27,-0.21,0.08),(-0.02,-0.17,0.30)),(1,(0.28,-0.23,-0.01),(0.12,-0.23,0.12))):
        sh=(sx*0.21,0.0,0.01)
        m.cyl(sh,elbow,0.07,0.055,UNI,8); m.cyl(elbow,hand,0.055,0.042,UNI,8)
        m.dome((hand[0],hand[1]-0.02,hand[2]),0.043,0.055,0.043,SKIN,6,2)
    m.box((0.14,-0.265,0.02),(0.055,0.11,0.24),WOOD,yaw=-18,pitch=-12)
    m.box((0.055,-0.195,0.25),(0.05,0.065,0.34),WOOD,yaw=-18,pitch=-12)
    m.cyl((0.02,-0.155,0.33),(-0.13,-0.055,0.80),0.018,0.015,GUN,6)
    m.cyl((-0.13,-0.055,0.80),(-0.17,-0.025,0.94),0.012,0.002,STEEL,4)
    m.box((0.07,-0.14,0.2),(0.02,0.03,0.08),GUN,yaw=-18,pitch=-12)
    return m

def truck():
    m=M(); body=T(0.95); dk=T(0.7); tyre=C('1c1b19')
    m.box((0,0.34,0.0),(0.74,0.1,2.1),C('2c2d28'))
    m.box((0,0.55,0.88),(0.52,0.32,0.46),body)                 # motor kaputu
    m.box((0,0.55,1.12),(0.4,0.26,0.03),C('3a3b36'))
    m.box((0,0.72,0.40),(0.78,0.62,0.52),body)                 # kabin
    m.box((0,0.87,0.665),(0.66,0.2,0.012),C('7fa8c4'))
    for sx in (-0.393,0.393): m.box((sx,0.86,0.42),(0.012,0.2,0.34),C('7fa8c4'))
    m.box((0,0.52,-0.52),(0.86,0.26,1.16),dk)                  # kasa
    canvas=C('8d8259')
    def arch(z): return [(-0.42,0.65,z),(-0.42,0.98,z),(-0.24,1.12,z),(0.24,1.12,z),(0.42,0.98,z),(0.42,0.65,z)]
    m.loft([arch(-1.08),arch(0.02)],canvas)
    for z in (0.78,-0.35,-0.85):
        for sx in (-0.44,0.44):
            m.cyl((sx-0.09,0.23,z),(sx+0.09,0.23,z),0.23,0.23,tyre,10)
            m.cyl((sx*1.22,0.23,z),(sx*1.24,0.23,z),0.09,0.08,STEEL,8)
    for sx in (-0.2,0.2): m.cyl((sx,0.55,1.11),(sx,0.55,1.15),0.055,0.06,C('e6dfae'),6)
    return m

def tank():
    m=M(); hull=T(1.0); dk=T(0.72); track=C('26241f'); wheel=C('3c3a33')
    for sx in (-0.66,0.66):
        prof=[(0.02,-0.95),(0.02,0.9),(0.2,1.17),(0.44,1.12),(0.44,-1.12),(0.2,-1.17)]
        m.loft([[(sx-0.16,y,z) for y,z in prof],[(sx+0.16,y,z) for y,z in prof]],track)
        side=1 if sx>0 else -1
        for k in range(6):
            z=-0.85+k*0.34
            m.cyl((sx+side*0.13,0.18,z),(sx+side*0.19,0.18,z),0.155,0.155,wheel,10)
            m.cyl((sx+side*0.18,0.18,z),(sx+side*0.21,0.18,z),0.055,0.05,STEEL,6)
        for k in range(17): m.box((sx,0.452,-1.08+k*0.135),(0.34,0.03,0.06),C('45423a'))
        m.box((sx,0.49,0.0),(0.38,0.04,2.36),dk)
        m.box((sx,0.55,-0.45),(0.3,0.1,0.55),dk)
    prof=[(0.22,-1.12),(0.22,0.98),(0.46,1.18),(0.72,0.72),(0.74,-1.0),(0.50,-1.14)]
    m.loft([[(-0.52,y,z) for y,z in prof],[(0.52,y,z) for y,z in prof]],hull)
    def oct_(y,rx,f,b,cz=-0.12): return [(-rx*0.55,y,cz+f),(rx*0.55,y,cz+f),(rx,y,cz+f*0.45),(rx,y,cz-b*0.6),(rx*0.65,y,cz-b),(-rx*0.65,y,cz-b),(-rx,y,cz-b*0.6),(-rx,y,cz+f*0.45)]
    m.loft([oct_(0.73,0.5,0.52,0.58),oct_(0.86,0.53,0.55,0.62),oct_(1.06,0.40,0.38,0.52)],hull)
    m.box((0,0.89,0.46),(0.42,0.22,0.14),dk)
    m.cyl((0,0.89,0.5),(0,0.90,0.92),0.085,0.07,dk,8)
    m.cyl((0,0.90,0.9),(0,0.91,1.66),0.048,0.043,C('33332f'),8)
    m.cyl((0,0.91,1.64),(0,0.91,1.80),0.068,0.068,C('2a2a27'),8)
    m.cyl((-0.17,1.05,-0.28),(-0.17,1.17,-0.28),0.17,0.15,dk,9)
    m.cyl((-0.17,1.17,-0.28),(-0.17,1.20,-0.28),0.11,0.11,hull,9)
    m.cyl((0.2,1.06,-0.1),(0.2,1.12,-0.1),0.11,0.11,dk,8)
    m.cyl((0.3,1.08,-0.5),(0.33,1.75,-0.56),0.008,0.004,GUN,4)
    m.cyl((0.2,1.12,-0.05),(0.2,1.14,0.35),0.018,0.012,GUN,5)
    m.box((0.22,0.66,0.93),(0.2,0.07,0.1),dk,pitch=30)
    for sx in (-0.25,0.25): m.cyl((sx,0.45,-1.17),(sx,0.72,-1.2),0.07,0.07,C('5a3b2a'),7)
    for sx in (-0.4,0.4): m.cyl((sx,0.68,0.86),(sx,0.68,0.93),0.05,0.06,C('d8d2a8'),6)
    return m

def plane():
    m=M(); body=T(1.0); wing=T(0.86); dk=C('22231f')
    def ring(z,rx,ry,y=0.0): return [(rx*math.cos(2*math.pi*k/10),y+ry*math.sin(2*math.pi*k/10),z) for k in range(10)]
    m.loft([ring(-1.15,0.02,0.05,0.04),ring(-0.7,0.09,0.11,0.02),ring(-0.1,0.17,0.19),ring(0.45,0.19,0.20),ring(0.8,0.17,0.17),ring(0.9,0.16,0.16)],body)
    m.cyl((0,0,0.88),(0,0,1.02),0.165,0.14,C('4a4d48'),10)
    m.cyl((0,0,1.0),(0,0,1.18),0.075,0.01,C('c9b23a'),8)
    m.box((0,0,1.07),(0.05,0.82,0.02),dk); m.box((0,0,1.07),(0.82,0.05,0.02),dk)
    def wing_(sx,root_z,y,span,c0,c1,sweep,th,col,dih):
        r=[(0,y+th,root_z),(0,y,root_z+c0*0.5),(0,y-th,root_z),(0,y,root_z-c0*0.5)]
        mid=[(sx*span*0.75,y+dih*0.75+th*0.6,root_z-sweep*0.75),(sx*span*0.75,y+dih*0.75,root_z-sweep*0.75+c1*0.62),(sx*span*0.75,y+dih*0.75-th*0.6,root_z-sweep*0.75),(sx*span*0.75,y+dih*0.75,root_z-sweep*0.75-c1*0.6)]
        tip=[(sx*span,y+dih,root_z-sweep-0.02),(sx*span,y+dih,root_z-sweep+c1*0.2),(sx*span,y+dih-0.005,root_z-sweep-0.02),(sx*span,y+dih,root_z-sweep-c1*0.25)]
        m.loft([r,mid,tip],col)
    for sx in (-1,1):
        wing_(sx,0.25,-0.07,1.45,0.62,0.34,0.14,0.04,wing,0.14)
        wing_(sx,-0.92,0.05,0.56,0.34,0.2,0.1,0.02,wing,0.0)
        m.cyl((sx*0.82,0.045,0.14),(sx*0.82,0.062,0.14),0.12,0.12,C('e8e4d8'),10)
        m.cyl((sx*0.82,0.058,0.14),(sx*0.82,0.072,0.14),0.065,0.065,C('2b2b2b'),10)
        m.cyl((sx*0.45,-0.07,0.45),(sx*0.45,-0.07,0.75),0.012,0.012,GUN,4)
    fin=[(-1.18,0.05),(-0.78,0.08),(-0.98,0.46),(-1.12,0.46)]
    m.loft([[(-0.018,y,z) for z,y in fin],[(0.018,y,z) for z,y in fin]],body)
    can=[(-0.18,0.15),(0.38,0.17),(0.25,0.30),(0.02,0.31)]
    m.loft([[(-0.085,y,z) for z,y in can],[(0.085,y,z) for z,y in can]],C('7fa8c4'))
    m.box((0,0.245,0.14),(0.18,0.13,0.02),dk)
    return m

def hull_(m,L,W,h,col,keel,y0=0.0):
    def outline(sc,y,bow=1.0):
        pts=[(-W*0.38,-L/2),(W*0.38,-L/2),(W/2,-L*0.3),(W/2,L*0.18),(W*0.32,L*0.36),(0,L/2*bow),(-W*0.32,L*0.36),(-W/2,L*0.18),(-W/2,-L*0.3)]
        return [(x*sc,y,z*(0.96 if sc<1 else 1)) for x,z in pts]
    m.loft([outline(0.66,y0,0.93),outline(0.9,y0+h*0.35,0.97)],keel)
    m.loft([outline(0.9,y0+h*0.35,0.97),outline(1.0,y0+h)],col)

def warship():
    m=M(); gry=T(0.9); lt=T(1.0); deck=C('8a7350'); dk=C('2c2e30')
    hull_(m,3.4,0.66,0.34,C('6f767c'),C('7a2b22'))
    m.box((0,0.35,-0.15),(0.5,0.02,2.5),deck)
    m.box((0,0.45,-0.05),(0.4,0.18,1.1),C('868d93'))
    m.box((0,0.63,0.22),(0.3,0.2,0.34),C('969da3')); m.box((0,0.80,0.24),(0.24,0.14,0.2),lt)
    m.box((0,0.80,0.345),(0.22,0.05,0.01),dk)
    for z in (-0.12,-0.45):
        m.cyl((0,0.52,z),(0,0.92,z-0.04),0.11,0.095,C('7d848a'),9); m.cyl((0,0.92,z-0.04),(0,1.0,z-0.048),0.1,0.1,dk,9)
    m.cyl((0,0.8,0.2),(0,1.45,0.18),0.022,0.012,dk,5); m.box((0,1.25,0.19),(0.34,0.02,0.02),dk)
    for z,y,f in ((1.02,0.36,1),(0.66,0.47,1),(-0.93,0.36,-1),(-1.3,0.36,-1)):
        if y>0.4: m.cyl((0,0.35,z),(0,y,z),0.12,0.12,C('757c82'),8)
        m.cyl((0,y,z),(0,y+0.11,z),0.17,0.13,gry,8)
        for sx in (-0.055,0.055): m.cyl((sx,y+0.065,z+f*0.1),(sx,y+0.09,z+f*0.5),0.022,0.018,dk,6)
    for z in (-0.5,-0.15,0.3):
        for sx in (-0.25,0.25): m.cyl((sx,0.36,z),(sx,0.45,z),0.06,0.045,C('5d646a'),6); m.cyl((sx,0.44,z),(sx*1.45,0.52,z),0.012,0.01,dk,4)
    m.cyl((0,0.36,-1.62),(0,0.75,-1.68),0.012,0.008,dk,4); m.box((0,0.68,-1.77),(0.01,0.13,0.2),T(1.0))
    return m

def transport():
    m=M(); dk=C('2c2e30')
    hull_(m,2.5,0.72,0.36,C('5a4a3c'),C('6e2a20'))
    m.box((0,0.37,0),(0.56,0.02,1.8),C('8a7350'))
    for z,cols in ((0.62,T(1.0)),(0.22,T(0.8))):
        m.box((-0.14,0.49,z),(0.24,0.22,0.32),cols); m.box((0.15,0.46,z),(0.24,0.16,0.32),C('6b6446'))
    m.box((0,0.56,-0.55),(0.46,0.34,0.42),C('cfc8b8')); m.box((0,0.78,-0.5),(0.34,0.12,0.26),C('e4dfd0'))
    m.box((0,0.79,-0.365),(0.3,0.05,0.01),dk)
    m.cyl((0,0.8,-0.64),(0,1.14,-0.68),0.09,0.08,T(1.0),9); m.cyl((0,1.14,-0.68),(0,1.21,-0.69),0.085,0.085,dk,9)
    m.cyl((0,0.38,0.93),(0,1.05,0.93),0.018,0.012,dk,5); m.cyl((0,0.9,0.93),(0.02,0.55,0.4),0.008,0.008,dk,4)
    return m

def flagpole():
    m=M()
    m.cyl((0,0,0),(0,1.55,0),0.028,0.02,C('cfcfcf'),6)
    m.dome((0,1.55,0),0.05,0.06,0.05,C('e0bc3c'),6,2)
    m.cyl((0,0,0),(0,0.07,0),0.09,0.07,C('6a5a44'),8)
    return m

# ---------------- sehir parcalari ----------------
WIN=C('33404e'); ROOF_R=C('a8432f'); ROOF_B=C('4a5566'); ROOF_G=C('4f7d6a'); STONE=C('cfc6b0'); BRICK=C('9d5b43'); PLASTER=C('e3d8bd'); CONC=C('b9b6ad')

def windows(m,w,d,y,cols,rows,dy,cz=0.0,cx=0.0):
    for r in range(rows):
        for k in range(cols):
            x=cx-w/2+w*(k+0.5)/cols
            for s in (-1,1): m.face([(x-w/cols*0.25,y+r*dy,cz+s*(d/2+0.003)),(x+w/cols*0.25,y+r*dy,cz+s*(d/2+0.003)),(x+w/cols*0.25,y+r*dy+dy*0.5,cz+s*(d/2+0.003)),(x-w/cols*0.25,y+r*dy+dy*0.5,cz+s*(d/2+0.003))],WIN,(x,y+r*dy,cz))

def house(wall,roof):
    m=M()
    m.box((0,0.09,0),(0.22,0.18,0.3),wall); m.gable((0,0.18,0),0.26,0.11,0.33,roof)
    windows(m,0.22,0.3,0.06,2,1,0.12)
    m.box((0.06,0.27,-0.06),(0.035,0.09,0.035),BRICK)
    return m

def block():
    m=M()
    m.box((0,0.22,0),(0.44,0.44,0.24),PLASTER); m.box((0,0.455,0),(0.47,0.03,0.27),ROOF_B)
    windows(m,0.44,0.24,0.05,5,4,0.095)
    m.box((0.1,0.5,0),(0.08,0.06,0.08),CONC)
    return m

def church():
    m=M()
    m.box((0,0.13,-0.05),(0.24,0.26,0.46),STONE); m.gable((0,0.26,-0.05),0.28,0.16,0.48,ROOF_B)
    m.box((0,0.3,0.23),(0.17,0.6,0.17),STONE)
    m.cyl((0,0.6,0.23),(0,0.98,0.23),0.12,0.004,ROOF_G,4)
    m.box((0,1.02,0.23),(0.012,0.1,0.012),C('e0bc3c')); m.box((0,1.035,0.23),(0.05,0.012,0.012),C('e0bc3c'))
    windows(m,0.17,0.17,0.45,1,1,0.14,cz=0.23)
    return m

def mosque():
    m=M()
    m.box((0,0.13,0),(0.46,0.26,0.46),PLASTER)
    m.cyl((0,0.26,0),(0,0.34,0),0.18,0.18,STONE,12); m.dome((0,0.34,0),0.19,0.2,0.19,C('6f8f9c'),12,4)
    m.cyl((0,0.54,0),(0,0.62,0),0.01,0.004,C('e0bc3c'),5)
    for x,z in ((-0.17,0.17),(0.17,0.17),(-0.17,-0.17),(0.17,-0.17)): m.dome((x,0.26,z),0.065,0.07,0.065,C('6f8f9c'),8,2)
    for x in (-0.31,0.31):
        m.cyl((x,0,0.2),(x,0.78,0.2),0.038,0.03,STONE,8); m.cyl((x,0.58,0.2),(x,0.62,0.2),0.06,0.06,CONC,8)
        m.cyl((x,0.78,0.2),(x,0.98,0.2),0.036,0.002,ROOF_B,8)
    windows(m,0.46,0.46,0.07,4,1,0.14)
    return m

def factory():
    m=M()
    m.box((0,0.11,0),(0.56,0.22,0.36),BRICK)
    for k in range(3):
        x=-0.187+k*0.187
        a=[(x-0.093,0.22,-0.18),(x+0.093,0.22,-0.18),(x-0.093,0.33,-0.18)]
        m.loft([a,[(p[0],p[1],0.18) for p in a]],ROOF_B)
    windows(m,0.56,0.36,0.06,6,1,0.14)
    for x,h in ((-0.2,0.72),(-0.05,0.62)):
        m.cyl((x,0.2,-0.23),(x,h,-0.23),0.045,0.032,C('7d4434'),8); m.cyl((x,h,-0.23),(x,h+0.03,-0.23),0.04,0.04,C('2a2a2a'),8)
    for i,(x,y,r) in enumerate(((-0.17,0.84,0.07),(-0.11,0.95,0.09),(-0.02,1.04,0.075))): m.dome((x,y-r*0.4,-0.23),r,r*0.8,r,C('c9c9c6'),7,2)
    return m

def pagoda():
    m=M()
    m.box((0,0.03,0),(0.4,0.06,0.4),STONE)
    y=0.06
    for k,w in enumerate((0.26,0.2,0.14)):
        m.box((0,y+0.08,0),(w,0.16,w),C('a83a2c')); windows(m,w,w,y+0.04,2,1,0.12)
        y+=0.16
        def sq(r,yy): return [(-r,yy,-r),(r,yy,-r),(r,yy,r),(-r,yy,r)]
        m.loft([sq(w*0.92,y),sq(w*0.45,y+0.09)],C('2f4a45')); y+=0.07
    m.cyl((0,y,0),(0,y+0.2,0),0.02,0.003,C('e0bc3c'),6)
    return m

def tower():
    m=M()
    m.box((0,0.25,0),(0.3,0.5,0.3),CONC); windows(m,0.3,0.3,0.04,4,6,0.072)
    m.box((0,0.68,0),(0.22,0.36,0.22),CONC); windows(m,0.22,0.22,0.53,3,4,0.075)
    m.box((0,0.94,0),(0.13,0.16,0.13),STONE)
    m.cyl((0,1.02,0),(0,1.26,0),0.02,0.002,STEEL,5)
    return m

# ---------------- koy ve doga ----------------
def barn():
    m=M()
    m.box((0,0.085,0),(0.26,0.17,0.36),C('8c4a35')); m.gable((0,0.17,0),0.30,0.13,0.39,C('5b4636'))
    m.box((0,0.065,0.182),(0.09,0.13,0.008),C('4a3020'))
    return m
def windmill():
    m=M()
    m.cyl((0,0,0),(0,0.36,0),0.12,0.075,C('d8d0bb'),8); m.cyl((0,0.36,0),(0,0.47,0),0.095,0.004,C('6b4a38'),8)
    for k in range(4):
        a=math.radians(45+90*k); dx,dy=math.cos(a),math.sin(a)
        p=lambda r,w:(dx*r-dy*w,0.34+dy*r+dx*w,0.125)
        m.face([p(0.03,0),p(0.30,0),p(0.30,0.07),p(0.08,0.03)],C('efe8d2'),(0,0.34,0))
    windows(m,0.14,0.2,0.08,1,1,0.12)
    return m
def adobe():
    m=M()
    m.box((0,0.08,0),(0.26,0.16,0.26),C('d8b98a')); m.box((0,0.17,0),(0.28,0.025,0.28),C('b8956a'))
    m.box((0.17,0.055,0.03),(0.12,0.11,0.16),C('cfae7e'))
    windows(m,0.26,0.26,0.05,2,1,0.11)
    return m
def izba():
    m=M()
    m.box((0,0.08,0),(0.24,0.16,0.30),C('7a5a3c')); m.gable((0,0.16,0),0.30,0.16,0.34,C('4f4438'))
    windows(m,0.24,0.30,0.05,2,1,0.11)
    return m
def pine():
    m=M()
    m.cyl((0,0,0),(0,0.06,0),0.022,0.018,C('4f3b28'),4)
    m.cyl((0,0.045,0),(0,0.17,0),0.085,0.02,C('39573a'),5,False)
    m.cyl((0,0.11,0),(0,0.25,0),0.062,0.002,C('426342'),5,False)
    return m
def leaf():
    m=M()
    m.cyl((0,0,0),(0,0.09,0),0.02,0.016,C('5a432c'),4)
    m.loft([[(r*math.cos(2*math.pi*k/6),y,r*math.sin(2*math.pi*k/6)) for k in range(6)] for y,r in ((0.07,0.045),(0.12,0.085),(0.17,0.07),(0.205,0.015))],C('567545'))
    return m
def palm():
    m=M()
    m.cyl((0,0,0),(0.025,0.2,0),0.018,0.012,C('7a6040'),4)
    for k in range(5):
        a=2*math.pi*k/5
        m.face([(0.025,0.2,0),(0.025+0.06*math.cos(a-0.3),0.215,0.06*math.sin(a-0.3)),(0.025+0.13*math.cos(a),0.165,0.13*math.sin(a)),(0.025+0.06*math.cos(a+0.3),0.215,0.06*math.sin(a+0.3))],C('5d7f42'),(0.025,0.0,0))
    return m

def cannon():
    """sahra topu: piyade tumeninin yanindaki destek topu."""
    m=M(); body=T(0.8); dk=C('26241f')
    for sx in (-0.34,0.34):
        m.cyl((sx-0.05,0.26,0),(sx+0.05,0.26,0),0.26,0.26,dk,12)
        m.cyl((sx-0.06,0.26,0),(sx+0.06,0.26,0),0.09,0.09,STEEL,8)
    m.box((0,0.26,0),(0.62,0.08,0.1),body)
    m.box((0,0.42,0.06),(0.56,0.34,0.05),body,pitch=-8)
    m.cyl((0,0.42,-0.1),(0,0.55,0.62),0.075,0.06,body,8)
    m.cyl((0,0.55,0.60),(0,0.575,0.74),0.08,0.08,dk,8)
    for sx in (-1,1): m.cyl((sx*0.08,0.24,-0.05),(sx*0.3,0.04,-0.7),0.04,0.035,body,6)
    return m

MODELS={'cannon':cannon(),'s_thigh':thigh(),'s_shin':shin(),'s_torso':torso(),'s_arms':arms(),**{'s_head_'+k:head(k) for k in ('ger','brit','sov','usa','fra','ita','jap','tur','gen')},'truck':truck(),
    'v_barn':barn(),'v_mill':windmill(),'v_adobe':adobe(),'v_izba':izba(),'t_pine':pine(),'t_leaf':leaf(),'t_palm':palm(),'tank':tank(),'plane':plane(),
    'warship':warship(),'transport':transport(),'flagpole':flagpole(),
    'c_house':house(PLASTER,ROOF_R),'c_house2':house(STONE,ROOF_B),'c_block':block(),'c_church':church(),'c_mosque':mosque(),
    'c_factory':factory(),'c_pagoda':pagoda(),'c_tower':tower()}

def preview(path):
    from PIL import Image, ImageDraw
    cols=4; S=360; rows=(len(MODELS)+cols-1)//cols
    img=Image.new('RGB',(cols*S,rows*S),(120,150,110)); d=ImageDraw.Draw(img)
    yaw,pit=math.radians(215),math.radians(25)
    sun=norm((-0.45,0.85,-0.35))
    def view(p):
        x,y,z=p; x,z=x*math.cos(yaw)+z*math.sin(yaw), -x*math.sin(yaw)+z*math.cos(yaw)
        y,z=y*math.cos(pit)+z*math.sin(pit), -y*math.sin(pit)+z*math.cos(pit)
        return (x,y,z)
    for idx,(name,m) in enumerate(MODELS.items()):
        pv=[view(p) for p in m.v]
        xs=[p[0] for p in pv]; ys=[p[1] for p in pv]
        sc=S*0.85/max(max(xs)-min(xs),max(ys)-min(ys)); mx=(max(xs)+min(xs))/2; my=(max(ys)+min(ys))/2
        ox=(idx%cols)*S+S/2; oy=(idx//cols)*S+S/2
        tris=[m.i[k:k+3] for k in range(0,len(m.i),3)]
        tris.sort(key=lambda t:-sum(pv[i][2] for i in t))
        for t in tris:
            nv=view(m.n[t[0]])
            if nv[2]>0.02: continue
            c=m.c[t[0]]; l=0.55+0.6*max(0,dot(m.n[t[0]],sun))
            base=(c[0]*0.45,c[1]*0.55,c[2]*0.75) if c[3] else c[:3]
            d.polygon([(ox+(pv[i][0]-mx)*sc, oy-(pv[i][1]-my)*sc) for i in t], fill=tuple(min(255,int(v*l)) for v in base))
        d.text((ox-S/2+6,oy-S/2+4),f'{name} {len(tris)}t',fill=(0,0,0))
    img.save(path)

if __name__=='__main__':
    out=sys.argv[1]; os.makedirs(out,exist_ok=True)
    for n,m in MODELS.items(): m.save(os.path.join(out,n+'.bytes'))
    print({n:len(m.i)//3 for n,m in MODELS.items()})
    if os.environ.get('PREVIEW'): preview(os.environ['PREVIEW'])

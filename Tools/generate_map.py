#!/usr/bin/env python3
"""Iron Dawn harita uretici.
Natural Earth 10m admin-1 verisinden eyalet haritasi, komsuluk, deniz gecisleri, yukseklik ve
terrain bilgisini uretir. Cikti: Assets/Resources/Data/map.bytes + provinces.json
Kullanim: python3 generate_map.py <ne_10m_admin_1_states_provinces.geojson> <cikti_klasoru>
"""
import sys, json, math, struct, heapq
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

SRC, OUT = sys.argv[1], sys.argv[2]
W_, E_, S_, N_ = -12.0, 60.0, 27.0, 71.0
KY = 30.0
KX = KY * math.cos(math.radians(49))
WIDTH = int(round((E_ - W_) * KX)); HEIGHT = int(round((N_ - S_) * KY))
print("raster", WIDTH, HEIGHT)

def px(lon, lat): return ((lon - W_) * KX, (N_ - lat) * KY)

# ---------------- sahiplik (1 Ocak 1939) ----------------
ISO2TAG = {
 'DEU':'GER','AUT':'GER','POL':'POL','CZE':'CZE','SVK':'SLO','HUN':'HUN','ROU':'ROM','MDA':'ROM','BGR':'BUL',
 'GRC':'GRE','ALB':'ALB','SRB':'YUG','HRV':'YUG','SVN':'YUG','BIH':'YUG','MNE':'YUG','MKD':'YUG','KOS':'YUG',
 'ITA':'ITA','SMR':'ITA','VAT':'ITA','LBY':'ITA','FRA':'FRA','MCO':'FRA','AND':'FRA','DZA':'FRA','TUN':'FRA','MAR':'FRA',
 'SYR':'FRA','LBN':'FRA','GBR':'ENG','GIB':'ENG','MLT':'ENG','CYP':'ENG','ESB':'ENG','CYN':'ENG','WSB':'ENG',
 'JEY':'ENG','GGY':'ENG','IMN':'ENG','ISR':'ENG','JOR':'ENG','PSX':'ENG','PSE':'ENG','KWT':'ENG','IRL':'IRE',
 'ESP':'SPA','PRT':'POR','BEL':'BEL','LUX':'BEL','NLD':'NED','CHE':'SWI','LIE':'SWI','DNK':'DEN','SWE':'SWE',
 'NOR':'NOR','FIN':'FIN','ALD':'FIN','EST':'EST','LVA':'LAT','LTU':'LIT','RUS':'SOV','UKR':'SOV','BLR':'SOV',
 'GEO':'SOV','ARM':'SOV','AZE':'SOV','KAZ':'SOV','TKM':'SOV','UZB':'SOV','TUR':'TUR','EGY':'EGY','IRQ':'IRQ',
 'IRN':'IRN','SAU':'SAU'}
SKIP = {'USA','GRL','FRO','MRT','SAH','VNM'}
def owner_of(a3, nm):
    n = nm.lower()
    if a3 == 'POL':
        if any(k in n for k in ['lower silesia','dolno','opole','opolskie','lubusz','west pomeran','zachodniopomor','warmian','warmi']): return 'GER'
    if a3 == 'UKR':
        if any(k in n for k in ['lviv','lvov','ivano','ternopil','volyn','rivne']): return 'POL'
        if 'zakarpat' in n or 'transcarpat' in n: return 'HUN'
        if 'chernivts' in n or 'chernovts' in n: return 'ROM'
    if a3 == 'BLR':
        if any(k in n for k in ['brest','hrodna','grodno']): return 'POL'
    if a3 == 'LTU':
        if 'vilnius' in n: return 'POL'
        if 'klaip' in n: return 'GER'
    if a3 == 'RUS' and 'kaliningrad' in n: return 'GER'
    if a3 == 'TUR' and 'hatay' in n: return 'FRA'
    return ISO2TAG.get(a3)

AMIN = {'GER':15000,'TUR':15000,'POL':17000,'ENG':11000,'FRA':30000,'ITA':16000,'SOV':22000,'DEFAULT':20000}
LOCK = ['hatay','klaip','zakarpat','transcarpat']

data = json.load(open(SRC, encoding='utf-8'))
feats = []
for ft in data['features']:
    p = ft['properties']; g = ft['geometry']
    a3 = p.get('adm0_a3')
    if a3 in SKIP or not g: continue
    polys = [g['coordinates']] if g['type'] == 'Polygon' else g['coordinates']
    allx = [c[0] for pl in polys for c in pl[0]]; ally = [c[1] for pl in polys for c in pl[0]]
    if max(allx) < W_ or min(allx) > E_ or max(ally) < S_ or min(ally) > N_: continue
    name_en = p.get('name_en') or p.get('name') or '?'
    nm = p.get('name_tr') or p.get('name') or name_en
    tag = owner_of(a3, name_en + ' ' + (p.get('name') or ''))
    if tag is None: continue
    bb = (max(allx) - min(allx)) * (max(ally) - min(ally))
    feats.append(dict(a3=a3, name=nm, name_en=name_en, tag=tag, polys=polys, bb=bb))
print("features", len(feats))

# ---------------- rasterlestirme ----------------
img = Image.new('I', (WIDTH, HEIGHT), 0)
dr = ImageDraw.Draw(img)
order = sorted(range(len(feats)), key=lambda i: -feats[i]['bb'])
for i in order:
    f = feats[i]
    for pl in f['polys']:
        pts = [px(x, y) for x, y in pl[0]]
        if len(pts) >= 3: dr.polygon(pts, fill=i + 1)
raw = np.array(img, dtype=np.int32)
# 1px'lik bosluklari doldur
land = raw > 0
dist, (iy, ix) = ndimage.distance_transform_edt(~land, return_indices=True)
raw = np.where((raw == 0) & (dist <= 1.5), raw[iy, ix], raw)

# piksel alani (km2) satira gore
lat_rows = N_ - (np.arange(HEIGHT) + 0.5) / KY
km2_row = (111.32 * np.cos(np.radians(lat_rows)) / KX) * (110.57 / KY)
cnt = np.bincount(raw.ravel(), minlength=len(feats) + 1)
area = np.zeros(len(feats) + 1)
for y in range(HEIGHT):
    row = raw[y]; nz = row[row > 0]
    if nz.size: area += np.bincount(nz, minlength=len(feats) + 1) * km2_row[y]

def adjacency(arr):
    pairs = set()
    for a, b in ((arr[:, :-1], arr[:, 1:]), (arr[:-1, :], arr[1:, :])):
        m = (a != b) & (a > 0) & (b > 0)
        for u, v in set(zip(a[m].tolist(), b[m].tolist())):
            pairs.add((min(u, v), max(u, v)))
    return pairs

# ---------------- birlestirme ----------------
groups = {}
for i, f in enumerate(feats):
    n = i + 1
    if cnt[n] == 0: continue
    locked = any(k in f['name_en'].lower() for k in LOCK)
    groups[n] = dict(area=area[n], members=[n], tag=f['tag'], adm=f['a3'], adj=set(), locked=locked, best=(area[n], n))
for u, v in adjacency(raw):
    if u in groups and v in groups:
        groups[u]['adj'].add(v); groups[v]['adj'].add(u)

def amin(tag): return AMIN.get(tag, AMIN['DEFAULT'])
while True:
    small = sorted([g for g in groups if not groups[g]['locked'] and groups[g]['area'] < amin(groups[g]['tag'])],
                   key=lambda k: groups[k]['area'])
    done = False
    for k in small:
        g = groups[k]
        cand = [h for h in g['adj'] if groups[h]['tag'] == g['tag'] and not groups[h]['locked']]
        same_adm = [h for h in cand if groups[h]['adm'] == g['adm']]
        use = same_adm or cand
        if not use: continue
        h = min(use, key=lambda x: groups[x]['area'])
        H = groups[h]
        H['area'] += g['area']; H['members'] += g['members']
        if g['best'][0] > H['best'][0]: H['best'] = g['best']
        H['adj'] |= g['adj']; H['adj'].discard(h); H['adj'].discard(k)
        for o in g['adj']:
            if o in groups and o != h:
                groups[o]['adj'].discard(k); groups[o]['adj'].add(h)
        del groups[k]; done = True; break
    if not done: break

# kucuk izole parcalari at (Malta haric)
for k in list(groups):
    g = groups[k]
    if g['area'] < 250 and not g['adj']:
        del groups[k]
print("provinces", len(groups))

remap = np.zeros(len(feats) + 1, dtype=np.int32)
prov = []
for new_id, k in enumerate(sorted(groups, key=lambda x: (groups[x]['tag'], -groups[x]['area'])), start=1):
    g = groups[k]
    for m in g['members']: remap[m] = new_id
    prov.append(dict(id=new_id, key=k, name=feats[g['best'][1] - 1]['name'], tag=g['tag'], area=g['area'], adm=g['adm']))
ids = remap[raw].astype(np.uint16)
NP = len(prov)

# ---------------- sehirler ----------------
CITIES = [
 ("Berlin",13.40,52.52,20,"GER"),("Hamburg",9.99,53.55,10,""),("Köln",6.96,50.94,8,""),("Essen",7.01,51.46,12,""),("Münih",11.58,48.14,8,""),
 ("Frankfurt",8.68,50.11,8,""),("Stuttgart",9.18,48.78,6,""),("Leipzig",12.37,51.34,6,""),("Dresden",13.74,51.05,5,""),("Viyana",16.37,48.21,10,""),
 ("Königsberg",20.51,54.71,8,""),("Breslau",17.04,51.11,7,""),("Stettin",14.55,53.43,5,""),("Danzig",18.65,54.35,8,""),("Varşova",21.01,52.23,20,"POL"),
 ("Krakov",19.94,50.06,8,""),("Lviv",24.03,49.84,7,""),("Poznan",16.93,52.41,5,""),("Lodz",19.46,51.76,6,""),("Vilnius",25.28,54.69,5,""),
 ("Kaunas",23.90,54.90,12,"LIT"),("Riga",24.10,56.95,12,"LAT"),("Tallinn",24.75,59.44,12,"EST"),("Helsinki",24.94,60.17,14,"FIN"),("Viipuri",28.75,60.71,5,""),
 ("Stockholm",18.07,59.33,14,"SWE"),("Göteborg",11.97,57.71,5,""),("Malmö",13.00,55.60,3,""),("Oslo",10.75,59.91,12,"NOR"),("Bergen",5.32,60.39,4,""),("Narvik",17.43,68.44,5,""),
 ("Kopenhag",12.57,55.68,12,"DEN"),("Amsterdam",4.90,52.37,12,"NED"),("Rotterdam",4.48,51.92,8,""),("Brüksel",4.35,50.85,12,"BEL"),("Anvers",4.40,51.22,6,""),
 ("Paris",2.35,48.86,25,"FRA"),("Lyon",4.84,45.76,7,""),("Marsilya",5.37,43.30,8,""),("Bordeaux",-0.58,44.84,5,""),("Lille",3.06,50.63,6,""),("Strazburg",7.75,48.58,4,""),
 ("Toulouse",1.44,43.60,4,""),("Nantes",-1.55,47.22,4,""),("Cherbourg",-1.62,49.63,3,""),("Londra",-0.13,51.51,25,"ENG"),("Birmingham",-1.89,52.49,8,""),("Manchester",-2.24,53.48,7,""),
 ("Liverpool",-2.98,53.41,6,""),("Glasgow",-4.25,55.86,7,""),("Edinburgh",-3.19,55.95,4,""),("Portsmouth",-1.09,50.80,6,""),("Dover",1.31,51.13,4,""),("Belfast",-5.93,54.60,4,""),
 ("Dublin",-6.26,53.35,12,"IRE"),("Madrid",-3.70,40.42,15,"SPA"),("Barselona",2.17,41.39,9,""),("Valensiya",-0.38,39.47,5,""),("Sevilla",-5.98,37.39,5,""),("Lizbon",-9.14,38.72,12,"POR"),
 ("Porto",-8.61,41.15,4,""),("Roma",12.50,41.90,20,"ITA"),("Milano",9.19,45.46,10,""),("Torino",7.69,45.07,6,""),("Napoli",14.27,40.85,7,""),("Cenova",8.93,44.41,5,""),
 ("Trieste",13.77,45.65,4,""),("Palermo",13.36,38.12,4,""),("Taranto",17.23,40.47,3,""),("Trablus",13.19,32.89,6,""),("Bingazi",20.07,32.12,4,""),("Tobruk",23.98,32.08,5,""),
 ("Tunus",10.18,36.80,6,""),("Cezayir",3.06,36.75,6,""),("Vahran",-0.64,35.70,3,""),("Kazablanka",-7.59,33.57,5,""),("Kahire",31.24,30.04,15,"EGY"),("İskenderiye",29.92,31.20,8,""),
 ("Süveyş",32.55,29.97,6,""),("Kudüs",35.22,31.77,5,""),("Hayfa",34.99,32.79,4,""),("Şam",36.29,33.51,6,""),("Beyrut",35.50,33.89,5,""),("Halep",37.16,36.20,4,""),
 ("Bağdat",44.37,33.31,15,"IRQ"),("Basra",47.78,30.51,5,""),("Musul",43.12,36.34,5,""),("Tahran",51.39,35.69,15,"IRN"),("Tebriz",46.29,38.08,4,""),("İsfahan",51.67,32.65,3,""),
 ("İstanbul",28.98,41.01,15,""),("Ankara",32.85,39.93,20,"TUR"),("İzmir",27.14,38.42,8,""),("Adana",35.32,37.00,5,""),("Bursa",29.06,40.18,4,""),("Erzurum",41.27,39.90,4,""),
 ("Samsun",36.33,41.29,3,""),("Trabzon",39.72,41.00,3,""),("Diyarbakır",40.23,37.91,3,""),("Zonguldak",31.80,41.45,6,""),("Kayseri",35.48,38.72,3,""),("Konya",32.48,37.87,3,""),
 ("Mersin",34.64,36.80,3,""),("Kars",43.09,40.60,3,""),("Sivas",37.02,39.75,3,""),("Eskişehir",30.52,39.78,3,""),("Gaziantep",37.38,37.07,3,""),("Antakya",36.16,36.20,3,""),
 ("Edirne",26.56,41.67,3,""),("Çanakkale",26.41,40.15,4,""),("Karabük",32.62,41.20,4,""),("Belgrad",20.46,44.82,15,"YUG"),("Zagreb",15.98,45.81,5,""),("Saraybosna",18.41,43.86,3,""),
 ("Atina",23.73,37.98,12,"GRE"),("Selanik",22.94,40.64,5,""),("Sofya",23.32,42.70,12,"BUL"),("Bükreş",26.10,44.43,15,"ROM"),("Ploieşti",26.02,44.94,8,""),("Köstence",28.65,44.18,4,""),
 ("Kolozsvar",23.59,46.77,3,""),("Yaş",27.59,47.16,3,""),("Budapeşte",19.04,47.50,15,"HUN"),("Prag",14.42,50.08,15,"CZE"),("Brno",16.61,49.19,5,""),("Bratislava",17.11,48.15,8,"SLO"),
 ("Tiran",19.82,41.33,8,"ALB"),("Üsküp",21.43,42.00,3,""),("Zürih",8.54,47.38,5,""),("Bern",7.45,46.95,8,"SWI"),("Cenevre",6.14,46.20,3,""),
 ("Moskova",37.62,55.75,30,"SOV"),("Leningrad",30.32,59.93,15,""),("Kiev",30.52,50.45,10,""),("Harkov",36.23,49.99,8,""),("Odessa",30.72,46.48,6,""),("Stalingrad",44.52,48.71,8,""),
 ("Rostov",39.72,47.24,6,""),("Sivastopol",33.52,44.62,5,""),("Minsk",27.56,53.90,7,""),("Smolensk",32.04,54.78,4,""),("Murmansk",33.08,68.97,5,""),("Arhangelsk",40.54,64.54,3,""),
 ("Bakü",49.87,40.41,12,""),("Tiflis",44.79,41.72,6,""),("Erivan",44.51,40.18,3,""),("Grozni",45.69,43.32,4,""),("Voronej",39.20,51.67,4,""),("Kuybişev",50.10,53.20,5,""),
 ("Kazan",49.12,55.79,4,""),("Gorki",44.00,56.33,5,""),("Saratov",46.03,51.53,4,""),("Stalino",37.80,48.00,7,""),("Dnepropetrovsk",35.05,48.46,6,""),("Magnitogorsk",58.98,53.41,5,""),
 ("Ufa",55.97,54.74,4,""),("Perm",56.25,58.01,4,""),("Aşkabat",58.38,37.96,3,""),("Kuveyt",47.98,29.37,3,""),("Petrozavodsk",34.35,61.78,3,""),("Tobolsk",59.5,56.5,0,""),
]
def prov_at(lon, lat):
    x, y = px(lon, lat); x = int(x); y = int(y)
    if not (0 <= x < WIDTH and 0 <= y < HEIGHT): return 0
    v = int(ids[y, x])
    if v: return v
    for r in range(1, 9):
        sub = ids[max(0, y - r):y + r + 1, max(0, x - r):x + r + 1]
        nz = sub[sub > 0]
        if nz.size: return int(np.bincount(nz).argmax())
    return 0
for p in prov: p['cities'] = []; p['vp'] = 0
capitals = {}
for name, lon, lat, vp, cap in CITIES:
    pid = prov_at(lon, lat)
    if pid == 0 or vp == 0: continue
    p = prov[pid - 1]; cx, cy = px(lon, lat)
    p['cities'].append(dict(name=name, vp=vp, x=round(cx, 1), y=round(cy, 1)))
    p['vp'] += vp
    if cap: capitals[cap] = pid

# ---------------- komsuluk ----------------
land_adj = adjacency(ids.astype(np.int32))
neighbors = {i: set() for i in range(1, NP + 1)}
for u, v in land_adj: neighbors[u].add(v); neighbors[v].add(u)
landmask = ids > 0
R = 14
d2, (jy, jx) = ndimage.distance_transform_edt(~landmask, return_indices=True)
expd = np.where(d2 <= R, ids[jy, jx], 0).astype(np.int32)
comp, ncomp = ndimage.label(landmask)
pcomp = {}
ys, xs = np.nonzero(ids)
for i in range(NP): pass
cm = {}
for pid in range(1, NP + 1):
    m = np.argwhere(ids == pid)
    if len(m): cm[pid] = int(comp[m[0][0], m[0][1]])
sea = {i: set() for i in range(1, NP + 1)}
for u, v in adjacency(expd):
    if (u, v) in land_adj or cm.get(u) == cm.get(v): continue
    sea[u].add(v); sea[v].add(u)

# ---------------- yukseklik ----------------
HS = 4; HW = WIDTH // HS; HH = HEIGHT // HS
gx, gy = np.meshgrid(np.arange(HW), np.arange(HH))
glon = W_ + (gx * HS + HS / 2) / KX; glat = N_ - (gy * HS + HS / 2) / KY
RIDGES = [
 ([(6.5,44.2),(7,45.5),(8.5,46.2),(10.5,46.5),(12.5,46.8),(14.5,46.6),(16.5,47.2)],1.0,1.3),
 ([(-1.8,43.2),(0,42.7),(3.0,42.4)],0.9,0.6),
 ([(17.5,49.1),(19.5,49.3),(22,49.0),(24.5,48.3),(25.5,47.2),(25.8,46),(24,45.5),(22.5,45.2)],0.8,0.9),
 ([(14,45.5),(16.5,44.2),(18.5,43),(20,42),(22,41.8)],0.7,0.8),([(22.5,43.5),(25,42.8),(28,42.8)],0.6,0.5),
 ([(23.5,42),(25.5,41.6)],0.7,0.5),([(20.8,40.5),(21.5,39.2),(22,38.5)],0.7,0.5),
 ([(8.5,44.5),(11.5,44),(13.5,42.5),(15.5,41),(16.2,39.5),(15.5,38.2)],0.6,0.4),
 ([(37.5,44.5),(40,43.5),(43,42.8),(46,42.4),(48.5,41.9)],1.0,0.9),
 ([(30,37.2),(33,36.8),(36.5,37.4),(38.5,37.8)],0.8,0.6),([(31,41.2),(35,41.0),(38,40.7),(41,40.6),(43,40.5)],0.7,0.5),
 ([(41,39.5),(44,38.8)],0.8,0.9),([(44,37),(46.5,34.5),(49,32),(51,30)],0.8,0.9),([(49,37),(52,36.2),(56,36.5)],0.9,0.6),
 ([(5.5,59.5),(7,61.5),(10,63),(13,65.5),(16.5,67.8),(20,69),(24,70)],0.8,1.1),
 ([(59,54),(59.8,60),(60,64),(60,68)],0.5,0.6),([(-7,31.5),(-3,33.2),(0,34.5),(4,35.5),(8,35.5),(10,34.5)],0.8,0.8),
 ([(-3.5,37.0),(-2,37.1)],0.7,0.35),([(-8,43),(-4.5,43)],0.7,0.35),([(-6,40.3),(-3.5,40.8)],0.5,0.35),([(-2,41.8),(-1,40.5)],0.4,0.35),
 ([(-5,56.8),(-4,57.5)],0.5,0.55),([(-2.2,54.5),(-2.1,53.5)],0.3,0.3),([(-3.8,52.5),(-3.6,53)],0.4,0.4),
 ([(3,45),(2.5,44.5)],0.4,0.6),([(7.2,47.6),(8.2,48.4)],0.4,0.35),([(15,50.7),(17,50.3)],0.4,0.4),
 ([(34,28.5),(34.2,28.9)],0.6,0.5),([(36,34),(36.5,33.2)],0.7,0.35),([(9.1,42.5),(9.1,41.8)],0.6,0.3),([(15,37.8)],0.5,0.3),
 ([(9.2,40.5),(9.2,39.8)],0.4,0.3),([(24.5,35.3)],0.5,0.4),([(32.8,34.9),(33.2,35.1)],0.4,0.3),
]
def seg_dist(px_, py_, ax, ay, bx, by):
    vx, vy = bx - ax, by - ay; wx, wy = px_ - ax, py_ - ay
    L = vx * vx + vy * vy
    t = np.clip((wx * vx + wy * vy) / L, 0, 1) if L > 0 else 0
    cx, cy = ax + t * vx, ay + t * vy
    return np.hypot((px_ - cx) * math.cos(math.radians(48)), py_ - cy)
H = np.zeros((HH, HW), dtype=np.float32)
for pts, h, wd in RIDGES:
    sig = wd / 2
    if len(pts) == 1:
        d = np.hypot((glon - pts[0][0]) * math.cos(math.radians(48)), glat - pts[0][1])
    else:
        d = np.min([seg_dist(glon, glat, *pts[i], *pts[i + 1]) for i in range(len(pts) - 1)], axis=0)
    H = np.maximum(H, h * np.exp(-d * d / (2 * sig * sig)))
rng = np.random.RandomState(7)
noise = ndimage.gaussian_filter(rng.rand(HH, HW).astype(np.float32), 3) 
noise = (noise - noise.min()) / (noise.max() - noise.min())
H = np.clip(H + (noise - 0.5) * 0.22, 0, 1)
sub = ids[HS // 2::HS, HS // 2::HS][:HH, :HW]
H = np.where(sub > 0, H, 0).astype(np.float32)
H8 = (np.clip(H, 0, 1) * 255).astype(np.uint8)

# ---------------- terrain ----------------
def terrain_for(p):
    m = (sub == p['id'])
    ph = float(H[m].mean()) if m.any() else 0.0
    ys_, xs_ = np.nonzero(ids == p['id'])
    cx = float(xs_.mean()); cy = float(ys_.mean())
    lon = W_ + cx / KX; lat = N_ - cy / KY
    tag = p['tag']
    if ph >= 0.40: return 3, lon, lat
    if ph >= 0.2: return 2, lon, lat
    desert = False
    if lat < 34.5 and lon > -10 and tag in ('EGY','SAU','IRQ','ITA','FRA','IRN'): desert = True
    if tag == 'SOV' and lon > 50 and lat < 43: desert = True
    if tag == 'IRN' and lat < 34 and lon > 50: desert = True
    if tag == 'FRA' and lat < 33 : desert = True
    if desert: return 4, lon, lat
    if (23 <= lon <= 31 and 51.3 <= lat <= 53.2) or (28.5 <= lon <= 29.8 and 44.5 <= lat <= 45.5) or (46.5<=lon<=48 and 30<=lat<=32): return 5, lon, lat
    if lat >= 57 or (22 <= lon <= 40 and 52 <= lat <= 57) or (tag in ('SWE','FIN','NOR')) : return 1, lon, lat
    if p['vp'] >= 15 and p['area'] < 25000: return 6, lon, lat
    return 0, lon, lat
outp = []
for p in prov:
    t, lon, lat = terrain_for(p)
    m = np.argwhere(ids == p['id'])
    cen = m.mean(axis=0)
    j = np.argmin(((m - cen) ** 2).sum(axis=1)); cy, cx = m[j]
    coastal = False
    ym0, ym1 = max(0, m[:,0].min() - 1), min(HEIGHT, m[:,0].max() + 2)
    xm0, xm1 = max(0, m[:,1].min() - 1), min(WIDTH, m[:,1].max() + 2)
    blk = ids[ym0:ym1, xm0:xm1]; msk = blk == p['id']
    dil = ndimage.binary_dilation(msk)
    coastal = bool(((dil & ~msk) & (blk == 0)).any())
    ind = p['vp'] + 0.25 * math.sqrt(p['area'] / 1000.0)
    outp.append(dict(id=p['id'], name=p['name'], tag=p['tag'], cx=int(cx), cy=int(cy), area=int(p['area']), terrain=t,
        coastal=coastal, vp=p['vp'], ind=round(ind, 2), nb=sorted(neighbors[p['id']]), sea=sorted(sea[p['id']]), cities=p['cities']))
# denizden komsu olmayan ama sea listesi bos olanlari olduguna birak

# ---------------- cikti ----------------
import os
os.makedirs(OUT, exist_ok=True)
flat = ids.ravel()
chg = np.nonzero(np.diff(flat))[0] + 1
starts = np.concatenate(([0], chg)); lens = np.diff(np.concatenate((starts, [flat.size])))
vals = flat[starts]
rl = []
for v, l in zip(vals.tolist(), lens.tolist()):
    while l > 65535: rl.append((v, 65535)); l -= 65535
    rl.append((v, l))
with open(os.path.join(OUT, 'map.bytes'), 'wb') as f:
    f.write(b'IDMP'); f.write(struct.pack('<iiiii', WIDTH, HEIGHT, HW, HH, len(rl)))
    f.write(H8.tobytes())
    for v, l in rl: f.write(struct.pack('<HH', v, l))
meta = dict(width=WIDTH, height=HEIGHT, west=W_, east=E_, south=S_, north=N_, kx=KX, ky=KY,
            provinces=outp, capTags=list(capitals.keys()), capIds=[capitals[k] for k in capitals])
json.dump(meta, open(os.path.join(OUT, 'provinces.json'), 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':'))
print("provinces:", NP, "runs:", len(rl), "capitals:", len(capitals))

# onizleme
rngc = np.random.RandomState(3)
tagcol = {}
pal = np.zeros((NP + 1, 3), dtype=np.uint8); pal[0] = (40, 90, 140)
for p in prov:
    if p['tag'] not in tagcol: tagcol[p['tag']] = rngc.randint(60, 230, 3)
    pal[p['id']] = tagcol[p['tag']]
rgb = pal[ids]
bd = np.zeros(ids.shape, bool); bd[:, 1:] |= ids[:, 1:] != ids[:, :-1]; bd[1:, :] |= ids[1:, :] != ids[:-1, :]
rgb[bd] = (rgb[bd] * 0.45).astype(np.uint8)
Image.fromarray(rgb).save(os.environ.get('PREVIEW','preview.png'))
print("per tag:", {t: sum(1 for p in prov if p['tag'] == t) for t in sorted(tagcol)})
print("missing capitals:", [t for t in tagcol if t not in capitals])

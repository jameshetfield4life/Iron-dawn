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
W_, E_, S_, N_ = -127.0, 147.0, 22.0, 71.0
KY = 30.0
KX = KY * math.cos(math.radians(49))
# parcali boylam: ABD - Atlantik(sikisik) - Avrupa(tam olcek) - Orta Asya(sikisik) - Dogu Asya
LON_K = [-127.0, -65.0, -12.0, 60.0, 100.0, 147.0]
U_K   = [0.0,     31.0,  45.0, 117.0, 131.0, 163.0]
def lon2x(lon): return np.interp(lon, LON_K, U_K) * KX
def x2lon(x): return np.interp(np.asarray(x) / KX, U_K, LON_K)
WIDTH = int(round(U_K[-1] * KX)); HEIGHT = int(round((N_ - S_) * KY))
print("raster", WIDTH, HEIGHT)

def px(lon, lat): return (float(lon2x(lon)), (N_ - lat) * KY)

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
 'IRN':'IRN','SAU':'SAU',
 'USA':'USA','CAN':'CAN','MEX':'MEX','CHN':'CHI','TWN':'JAP','KOR':'JAP','PRK':'JAP','JPN':'JAP','MNG':'MON','KGZ':'SOV','TJK':'SOV',
 'IND':'ENG','PAK':'ENG','BGD':'ENG','MMR':'ENG','NPL':'ENG','BTN':'ENG','KAS':'ENG','HKG':'ENG','MAC':'POR','AFG':'AFG','VNM':'FRA','LAO':'FRA','ISL':'DEN','BHS':'ENG'}
SKIP = {'GRL','FRO','MRT','SAH'}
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
    if a3 == 'CHN' and any(k in n for k in ['heilongjiang','jilin','liaoning']): return 'MAN'
    if a3 == 'USA' and ('alaska' in n or 'hawaii' in n): return None
    return ISO2TAG.get(a3)

AMIN = {'USA':200000,'CAN':450000,'MEX':200000,'CHI':200000,'MAN':90000,'JAP':14000,'MON':300000,'AFG':100000,'GER':15000,'TUR':15000,'POL':17000,'ENG':11000,'FRA':30000,'ITA':16000,'SOV':22000,'DEFAULT':20000}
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

FAR = set()
for i, f in enumerate(feats):
    xs_ = [c[0] for pl in f['polys'] for c in pl[0]]
    mx = sum(xs_) / len(xs_)
    if mx > 60 or mx < -30: FAR.add(i + 1)
def amin(k):
    g = groups[k]; a = AMIN.get(g['tag'], AMIN['DEFAULT'])
    if g['best'][1] in FAR and g['tag'] in ('SOV','ENG'): a = 260000
    return a
while True:
    small = sorted([g for g in groups if not groups[g]['locked'] and groups[g]['area'] < amin(g)],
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
 ("Washington",-77.04,38.90,20,"USA"),("New York",-74.00,40.71,25,""),("Chicago",-87.63,41.88,15,""),("Detroit",-83.05,42.33,12,""),("Boston",-71.06,42.36,6,""),
 ("Pittsburgh",-80.0,40.44,8,""),("Atlanta",-84.39,33.75,5,""),("Miami",-80.19,25.76,4,""),("New Orleans",-90.07,29.95,5,""),("Houston",-95.37,29.76,6,""),("Dallas",-96.8,32.78,4,""),
 ("Denver",-104.99,39.74,4,""),("Los Angeles",-118.24,34.05,12,""),("San Francisco",-122.42,37.77,10,""),("Seattle",-122.33,47.61,6,""),("St. Louis",-90.2,38.63,5,""),
 ("Ottawa",-75.70,45.42,10,"CAN"),("Montreal",-73.57,45.50,6,""),("Toronto",-79.38,43.65,6,""),("Vancouver",-123.12,49.28,4,""),("Halifax",-63.57,44.65,4,""),("Meksiko",-105.0,23.2,6,"MEX"),
 ("Tokyo",139.69,35.69,30,"JAP"),("Osaka",135.50,34.69,15,""),("Nagoya",136.91,35.18,8,""),("Hiroşima",132.46,34.39,5,""),("Nagasaki",129.87,32.75,4,""),("Sapporo",141.35,43.06,4,""),
 ("Sendai",140.87,38.27,3,""),("Seul",126.98,37.57,8,""),("Pyongyang",125.75,39.02,4,""),("Taipei",121.56,25.03,4,""),("Harbin",126.64,45.75,6,""),("Mukden",123.43,41.80,8,""),
 ("Hsinking",125.32,43.82,8,"MAN"),("Çongçing",106.55,29.56,20,"CHI"),("Pekin",116.40,39.90,10,""),("Şanghay",121.47,31.23,12,""),("Nanking",118.80,32.06,8,""),("Vuhan",114.30,30.59,8,""),
 ("Xian",108.94,34.34,6,""),("Chengdu",104.07,30.57,5,""),("Kanton",113.26,23.13,6,""),("Lanzhou",103.83,36.06,3,""),("Urumçi",87.62,43.82,3,""),("Ulan Batur",106.9,47.92,8,"MON"),
 ("Kabil",69.17,34.53,6,"AFG"),("Delhi",77.21,28.61,10,""),("Kalküta",88.36,22.57,8,""),("Karaçi",67.0,24.86,5,""),("Vladivostok",131.9,43.12,8,""),("Habarovsk",135.08,48.48,4,""),
 ("İrkutsk",104.3,52.29,4,""),("Novosibirsk",82.9,55.03,6,""),("Omsk",73.37,54.99,4,""),("Taşkent",69.24,41.30,5,""),("Riyad",46.72,24.63,8,"SAU"),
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
glon = x2lon(gx * HS + HS / 2); glat = N_ - (gy * HS + HS / 2) / KY
RIDGES = [
 ([(-121,49),(-114,46),(-110,43),(-106,39),(-106,34),(-108,31)],0.85,3.0),([(-121,48),(-122,42),(-119,37),(-117,34)],0.7,1.4),
 ([(-85,34),(-81,37),(-78,40),(-74,43),(-71,45)],0.45,1.8),([(-105,27),(-101,23)],0.7,2.0),
 ([(130.5,32.5),(133,34.5),(137,35.8),(139,37),(140.5,39.5),(141,42),(143,43.3)],0.6,0.8),
 ([(72,36),(76,35),(80,31),(85,28.5),(90,28),(96,28.5)],1.0,3.0),([(70,42),(76,42),(80,43),(88,43),(95,43)],0.8,2.2),
 ([(84,50),(90,50),(98,52),(106,52),(115,56),(125,62),(135,64)],0.6,3.0),([(98,27),(102,31),(106,34),(111,34)],0.6,2.5),
 ([(65,34),(70,35.5)],0.8,2.0),([(126,37.5),(129,41)],0.5,1.0),([(132,45),(137,49)],0.45,1.6),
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
    lon = float(x2lon(cx)); lat = N_ - cy / KY
    tag = p['tag']
    if ph >= 0.40: return 3, lon, lat
    if ph >= 0.2: return 2, lon, lat
    desert = False
    if lat < 34.5 and lon > -10 and tag in ('EGY','SAU','IRQ','ITA','FRA','IRN'): desert = True
    if tag == 'SOV' and lon > 50 and lat < 43: desert = True
    if tag == 'IRN' and lat < 34 and lon > 50: desert = True
    if tag in ('MON','AFG') or (tag == 'CHI' and lon < 108 and lat > 36): desert = True
    if tag == 'USA' and -118 < lon < -102 and lat < 40: desert = True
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
SEAS = [
 ("Kuzey Pasifik",[(-126.5,45)]),("Kaliforniya Açıkları",[(-126,35),(-120,28)]),("Meksika Körfezi",[(-90,26),(-95,24)]),("Karayipler",[(-75,23.5),(-62,24)]),
 ("ABD Doğu Kıyısı",[(-73,35),(-77,31)]),("New England Açıkları",[(-66,41),(-60,44)]),("Labrador Denizi",[(-55,57),(-62,62)]),("Batı Atlantik",[(-50,36),(-55,27)]),
 ("Orta Atlantik",[(-35,45),(-38,30)]),("Kuzey Atlantik",[(-35,58),(-25,62)]),("Doğu Atlantik",[(-18,48),(-15,54)]),("Azor Suları",[(-20,33),(-25,26)]),
 ("İber Açıkları",[(-11,40),(-10.5,34)]),("Biskay Körfezi",[(-6,46)]),("Manş Denizi",[(-2,49.8)]),("Kuzey Denizi",[(3,56),(2,53)]),("İrlanda Denizi",[(-5,53.8),(-9,57)]),
 ("Norveç Denizi",[(2,65),(-8,66)]),("Barents Denizi",[(35,70.5),(20,70.8)]),("Baltık Denizi",[(19,56),(20,59.5)]),("Kara Denizi",[(70,70.8)]),
 ("Batı Akdeniz",[(4,39),(7,38)]),("Tiren Denizi",[(12,39.8)]),("Adriyatik",[(15,43)]),("Orta Akdeniz",[(17,35),(15,34)]),("Ege Denizi",[(25,38.5)]),("Doğu Akdeniz",[(29,33.5),(33,33)]),
 ("Karadeniz",[(34,43.3)]),("Kızıldeniz",[(36.5,25),(38,22.5)]),("Basra Körfezi",[(51,27)]),("Umman Denizi",[(62,23)]),
 ("Sarı Deniz",[(123,36)]),("Doğu Çin Denizi",[(125,29)]),("Güney Çin Denizi",[(117,22.3)]),("Japon Denizi",[(134,39.5)]),("Ohotsk Denizi",[(145,55),(146,50)]),
 ("Japonya Güneyi",[(135,30),(142,28)]),("Japonya Doğusu",[(145,37),(146,42)]),("Batı Pasifik",[(146,25)]),
]
DS = 3
water = (ids == 0)[::DS, ::DS].copy()
lab = np.zeros(water.shape, np.int32)
for k, (nm_, pts) in enumerate(SEAS):
    for lon, lat in pts:
        x, y = px(lon, lat); x = int(min(max(x / DS, 2), water.shape[1] - 3)); y = int(min(max(y / DS, 2), water.shape[0] - 3))
        sub_ = water[max(0,y-6):y+7, max(0,x-6):x+7]
        if not sub_.any(): print("seed karada:", nm_); continue
        yy, xx = np.nonzero(sub_); j = np.argmin((yy - (y - max(0,y-6)))**2 + (xx - (x - max(0,x-6)))**2)
        lab[max(0,y-6)+yy[j], max(0,x-6)+xx[j]] = k + 1
foot = ndimage.generate_binary_structure(2, 1); it = 0
while True:
    d_ = ndimage.grey_dilation(lab, footprint=foot if it % 2 == 0 else np.ones((3,3), bool))
    new = (lab == 0) & water & (d_ > 0)
    if not new.any(): break
    lab[new] = d_[new]; it += 1
full = np.repeat(np.repeat(lab, DS, 0), DS, 1)[:HEIGHT, :WIDTH]
full = np.pad(full, ((0, HEIGHT - full.shape[0]), (0, WIDTH - full.shape[1])), mode='edge')
# kiyi boslugunu doldur
dd, (ay, ax) = ndimage.distance_transform_edt(full == 0, return_indices=True)
full = np.where((full == 0) & (dd <= 6), full[ay, ax], full)
sea_ids = np.where(ids == 0, full, 0)
present = [k for k in range(1, len(SEAS) + 1) if (sea_ids == k).sum() > 50]
smap = np.zeros(len(SEAS) + 1, np.int32)
for i, k in enumerate(present): smap[k] = NP + 1 + i
allids = np.where(ids > 0, ids.astype(np.int32), smap[sea_ids])
extra = {NP + 1 + i: set() for i in range(len(present))}
coastsea = {p_['id']: set() for p_ in outp}
for u, v in adjacency(allids):
    if u <= NP and v > NP: coastsea[u].add(v); extra[v].add(u)
    elif v <= NP and u > NP: coastsea[v].add(u); extra[u].add(v)
    elif u > NP and v > NP: extra[u].add(v); extra[v].add(u)
def link(a, b):
    i = [s_[0] for s_ in SEAS].index(a) + 1; j = [s_[0] for s_ in SEAS].index(b) + 1
    u, v = int(smap[i]), int(smap[j])
    if u and v: extra[u].add(v); extra[v].add(u)
for a, b in [("Karadeniz","Ege Denizi"),("Baltık Denizi","Kuzey Denizi"),("İber Açıkları","Batı Akdeniz"),("Doğu Akdeniz","Kızıldeniz"),("Kızıldeniz","Umman Denizi"),
             ("Basra Körfezi","Umman Denizi"),("Meksika Körfezi","Karayipler"),("Sarı Deniz","Doğu Çin Denizi"),("Japon Denizi","Doğu Çin Denizi"),("Japon Denizi","Japonya Doğusu"),
             ("Güney Çin Denizi","Doğu Çin Denizi")]:
    link(a, b)
# dar bogazlar disinda deniz uzeri dogrudan gecis yok
R2 = 7
d3, (qy, qx) = ndimage.distance_transform_edt(~landmask, return_indices=True)
exp2 = np.where(d3 <= R2, ids[qy, qx], 0).astype(np.int32)
narrow = {i: set() for i in range(1, NP + 1)}
for u, v in adjacency(exp2):
    if (u, v) in land_adj or cm.get(u) == cm.get(v): continue
    narrow[u].add(v); narrow[v].add(u)
for p_ in outp:
    p_['sea'] = sorted(narrow[p_['id']])
    p_['nb'] = sorted(set(p_['nb']) | coastsea[p_['id']])
    p_['coastal'] = len(coastsea[p_['id']]) > 0
for i, k in enumerate(present):
    nid = NP + 1 + i
    m = np.argwhere(allids == nid); cen = np.median(m, axis=0)
    j = np.argmin(((m - cen) ** 2).sum(axis=1)); cy, cx = m[j]
    outp.append(dict(id=nid, name=SEAS[k-1][0], tag="", cx=int(cx), cy=int(cy), area=int(len(m)), terrain=7, coastal=False, vp=0, ind=0,
        nb=sorted(extra[nid]), sea=[], cities=[]))
ids = allids.astype(np.uint16)
print("deniz bolgesi:", len(present), "eksik:", [SEAS[k-1][0] for k in range(1,len(SEAS)+1) if k not in present])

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
pal = np.zeros((len(outp) + 1, 3), dtype=np.uint8); pal[0] = (40, 90, 140)
for i_ in range(NP + 1, len(outp) + 1): pal[i_] = (30 + (i_*23)%40, 70 + (i_*37)%50, 130 + (i_*17)%60)
for p in prov:
    if p['tag'] not in tagcol: tagcol[p['tag']] = rngc.randint(60, 230, 3)
    pal[p['id']] = tagcol[p['tag']]
rgb = pal[ids]
bd = np.zeros(ids.shape, bool); bd[:, 1:] |= ids[:, 1:] != ids[:, :-1]; bd[1:, :] |= ids[1:, :] != ids[:-1, :]
rgb[bd] = (rgb[bd] * 0.45).astype(np.uint8)
Image.fromarray(rgb).save(os.environ.get('PREVIEW','preview.png'))
print("per tag:", {t: sum(1 for p in prov if p['tag'] == t) for t in sorted(tagcol)})
print("missing capitals:", [t for t in tagcol if t not in capitals])

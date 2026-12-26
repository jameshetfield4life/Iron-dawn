#!/usr/bin/env python3
"""Iron Dawn harita uretici.
Natural Earth 10m admin-1 verisinden eyalet haritasi, komsuluk, deniz gecisleri, yukseklik ve
terrain bilgisini uretir. Cikti: Assets/Resources/Data/map.bytes + provinces.json
Kullanim: python3 generate_map.py <ne_10m_admin_1_states_provinces.geojson> <cikti_klasoru>
"""
import sys, os, json, math, struct, heapq
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

SRC, OUT, DEM = sys.argv[1], sys.argv[2], sys.argv[3]   # DEM: three-globe/example/img klasoru (NASA topografya + Blue Marble)
W_, E_, S_, N_ = -180.0, 180.0, -56.0, 78.0
KY = 27.0
KX = KY * math.cos(math.radians(49))
# parcali projeksiyon: Avrupa tam olcek, geri kalan dunya sikistirilmis
LON_K = [-180.0, -127.0, -82.0, -35.0, -12.0, 60.0, 100.0, 147.0, 180.0]
LON_R = [0.30, 0.50, 0.45, 0.30, 1.0, 0.36, 0.70, 0.35]
U_K = [0.0]
for i_, r_ in enumerate(LON_R): U_K.append(U_K[-1] + (LON_K[i_+1] - LON_K[i_]) * r_)
LAT_K = [-56.0, 22.0, 71.0, 78.0]
V_K = [0.0]
for i_, r_ in enumerate([0.55, 1.0, 0.45]): V_K.append(V_K[-1] + (LAT_K[i_+1] - LAT_K[i_]) * r_)
def lon2x(lon): return np.interp(lon, LON_K, U_K) * KX
def x2lon(x): return np.interp(np.asarray(x) / KX, U_K, LON_K)
def lat2y(lat): return (V_K[-1] - np.interp(lat, LAT_K, V_K)) * KY
def y2lat(y): return np.interp(V_K[-1] - np.asarray(y) / KY, V_K, LAT_K)
WIDTH = int(round(U_K[-1] * KX / 4)) * 4; HEIGHT = int(round(V_K[-1] * KY / 4)) * 4
print("raster", WIDTH, HEIGHT)

def px(lon, lat): return (float(lon2x(lon)), float(lat2y(lat)))

# ---------------- sahiplik (1 Ocak 1939) ----------------
ISO2TAG = {'DEU': 'GER', 'AUT': 'GER', 'POL': 'POL', 'CZE': 'CZE', 'SVK': 'SLO', 'HUN': 'HUN', 'ROU': 'ROM', 'MDA': 'ROM', 'BGR': 'BUL', 'GRC': 'GRE', 'ALB': 'ALB', 'SRB': 'YUG', 'HRV': 'YUG', 'SVN': 'YUG', 'BIH': 'YUG', 'MNE': 'YUG', 'MKD': 'YUG', 'KOS': 'YUG', 'ITA': 'ITA', 'SMR': 'ITA', 'VAT': 'ITA', 'LBY': 'ITA', 'ERI': 'ITA', 'SOM': 'ITA', 'FRA': 'FRA', 'MCO': 'FRA', 'AND': 'FRA', 'DZA': 'FRA', 'TUN': 'FRA', 'MAR': 'FRA', 'SYR': 'FRA', 'LBN': 'FRA', 'VNM': 'FRA', 'LAO': 'FRA', 'KHM': 'FRA', 'SEN': 'FRA', 'MLI': 'FRA', 'NER': 'FRA', 'TCD': 'FRA', 'CAF': 'FRA', 'COG': 'FRA', 'GAB': 'FRA', 'CMR': 'FRA', 'CIV': 'FRA', 'BFA': 'FRA', 'GIN': 'FRA', 'BEN': 'FRA', 'TGO': 'FRA', 'MRT': 'FRA', 'DJI': 'FRA', 'MDG': 'FRA', 'COM': 'FRA', 'NCL': 'FRA', 'PYF': 'FRA', 'WLF': 'FRA', 'SPM': 'FRA', 'BLM': 'FRA', 'MAF': 'FRA', 'GBR': 'ENG', 'GIB': 'ENG', 'MLT': 'ENG', 'CYP': 'ENG', 'ESB': 'ENG', 'CYN': 'ENG', 'WSB': 'ENG', 'JEY': 'ENG', 'GGY': 'ENG', 'IMN': 'ENG', 'ISR': 'ENG', 'JOR': 'ENG', 'PSX': 'ENG', 'PSE': 'ENG', 'KWT': 'ENG', 'IND': 'ENG', 'PAK': 'ENG', 'BGD': 'ENG', 'MMR': 'ENG', 'NPL': 'ENG', 'BTN': 'ENG', 'KAS': 'ENG', 'HKG': 'ENG', 'LKA': 'ENG', 'MYS': 'ENG', 'SGP': 'ENG', 'BRN': 'ENG', 'SDN': 'ENG', 'SDS': 'ENG', 'KEN': 'ENG', 'UGA': 'ENG', 'TZA': 'ENG', 'ZMB': 'ENG', 'ZWE': 'ENG', 'MWI': 'ENG', 'BWA': 'ENG', 'LSO': 'ENG', 'SWZ': 'ENG', 'NGA': 'ENG', 'GHA': 'ENG', 'SLE': 'ENG', 'GMB': 'ENG', 'SOL': 'ENG', 'OMN': 'ENG', 'ARE': 'ENG', 'QAT': 'ENG', 'BHR': 'ENG', 'GUY': 'ENG', 'JAM': 'ENG', 'TTO': 'ENG', 'BHS': 'ENG', 'BLZ': 'ENG', 'FJI': 'ENG', 'SLB': 'ENG', 'PNG': 'ENG', 'FLK': 'ENG', 'BRB': 'ENG', 'IRL': 'IRE', 'ESP': 'SPA', 'SAH': 'SPA', 'GNQ': 'SPA', 'PRT': 'POR', 'AGO': 'POR', 'MOZ': 'POR', 'GNB': 'POR', 'CPV': 'POR', 'STP': 'POR', 'TLS': 'POR', 'MAC': 'POR', 'BEL': 'BEL', 'LUX': 'BEL', 'COD': 'BEL', 'RWA': 'BEL', 'BDI': 'BEL', 'NLD': 'NED', 'IDN': 'NED', 'SUR': 'NED', 'CUW': 'NED', 'CHE': 'SWI', 'LIE': 'SWI', 'DNK': 'DEN', 'ISL': 'DEN', 'GRL': 'DEN', 'FRO': 'DEN', 'SWE': 'SWE', 'NOR': 'NOR', 'FIN': 'FIN', 'ALD': 'FIN', 'EST': 'EST', 'LVA': 'LAT', 'LTU': 'LIT', 'RUS': 'SOV', 'UKR': 'SOV', 'BLR': 'SOV', 'GEO': 'SOV', 'ARM': 'SOV', 'AZE': 'SOV', 'KAZ': 'SOV', 'TKM': 'SOV', 'UZB': 'SOV', 'KGZ': 'SOV', 'TJK': 'SOV', 'KAB': 'SOV', 'TUR': 'TUR', 'EGY': 'EGY', 'IRQ': 'IRQ', 'IRN': 'IRN', 'SAU': 'SAU', 'AFG': 'AFG', 'USA': 'USA', 'PHL': 'USA', 'PRI': 'USA', 'GUM': 'USA', 'CAN': 'CAN', 'MEX': 'MEX', 'CHN': 'CHI', 'TWN': 'JAP', 'KOR': 'JAP', 'PRK': 'JAP', 'JPN': 'JAP', 'MNG': 'MON', 'BRA': 'BRA', 'ARG': 'ARG', 'CHL': 'CHL', 'PER': 'PER', 'COL': 'COL', 'PAN': 'COL', 'VEN': 'VEN', 'BOL': 'BOL', 'PRY': 'PAR', 'URY': 'URU', 'ECU': 'ECU', 'CUB': 'CUB', 'HTI': 'HAI', 'DOM': 'HAI', 'GTM': 'CEN', 'HND': 'CEN', 'SLV': 'CEN', 'NIC': 'CEN', 'CRI': 'CEN', 'ETH': 'ITA', 'LBR': 'LIB', 'ZAF': 'SAF', 'NAM': 'SAF', 'AUS': 'AST', 'NZL': 'NZL', 'THA': 'SIA', 'YEM': 'YEM'}
SKIP = {'ATA','ATF','SGS','HMD','IOT','IOA','UMI','PCN','SHN','CLP','ATC','CSI','PGA'}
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
    return ISO2TAG.get(a3)

NEWAMIN = {'BRA':600000,'ARG':420000,'AST':700000,'SAF':350000,'ETH':300000,'CHL':250000,'PER':350000,'COL':350000,'VEN':350000,'BOL':400000,'CEN':80000,'CUB':50000,'HAI':30000,'SIA':170000,'NZL':80000,'DEN':20000,'NED':20000,'BEL':20000,'POR':20000}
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
lat_rows = y2lat(np.arange(HEIGHT) + 0.5)
dlon = np.abs(np.diff(x2lon(np.arange(0, WIDTH + 1)))).mean()
km2_row = np.zeros(HEIGHT)
dlat = y2lat(np.arange(HEIGHT)) - y2lat(np.arange(1, HEIGHT + 1))
km2_row = (111.32 * np.cos(np.radians(lat_rows)) / KX) * (110.57 * np.abs(dlat))
cnt = np.bincount(raw.ravel(), minlength=len(feats) + 1)
area = np.zeros(len(feats) + 1)
col_k = np.abs(np.diff(x2lon(np.arange(WIDTH + 1)))) * KX
for y in range(HEIGHT):
    row = raw[y]; m_ = row > 0
    if m_.any(): area += np.bincount(row[m_], weights=col_k[m_], minlength=len(feats) + 1) * km2_row[y]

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
    ys2 = [c[1] for pl in f['polys'] for c in pl[0]]; my = sum(ys2) / len(ys2)
    if mx > 60 or mx < -30 or my < 22: FAR.add(i + 1)
def amin(k):
    g = groups[k]; t = g['tag']
    if t in ('NED','POR','DEN','BEL') and g['best'][1] in FAR: return 300000
    if t == 'ECU': return 150000
    if t == 'PAR': return 160000
    if t in NEWAMIN: return NEWAMIN[t]
    far = g['best'][1] in FAR
    if far and t == 'SOV': return 320000
    if far and t == 'ENG': return 300000
    if far and t == 'FRA': return 300000
    if far and t == 'ITA': return 200000
    if t == 'CAN': return 600000
    return AMIN.get(t, AMIN['DEFAULT'])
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
    if g['area'] < (2500 if g['best'][1] in FAR else 250) and not g['adj']:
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
 ("Ottawa",-75.70,45.42,10,"CAN"),("Montreal",-73.57,45.50,6,""),("Toronto",-79.38,43.65,6,""),("Vancouver",-123.12,49.28,4,""),("Halifax",-63.57,44.65,4,""),("Meksiko",-99.13,19.43,12,"MEX"),
 ("Tokyo",139.69,35.69,30,"JAP"),("Osaka",135.50,34.69,15,""),("Nagoya",136.91,35.18,8,""),("Hiroşima",132.46,34.39,5,""),("Nagasaki",129.87,32.75,4,""),("Sapporo",141.35,43.06,4,""),
 ("Sendai",140.87,38.27,3,""),("Seul",126.98,37.57,8,""),("Pyongyang",125.75,39.02,4,""),("Taipei",121.56,25.03,4,""),("Harbin",126.64,45.75,6,""),("Mukden",123.43,41.80,8,""),
 ("Hsinking",125.32,43.82,8,"MAN"),("Çongçing",106.55,29.56,20,"CHI"),("Pekin",116.40,39.90,10,""),("Şanghay",121.47,31.23,12,""),("Nanking",118.80,32.06,8,""),("Vuhan",114.30,30.59,8,""),
 ("Xian",108.94,34.34,6,""),("Chengdu",104.07,30.57,5,""),("Kanton",113.26,23.13,6,""),("Lanzhou",103.83,36.06,3,""),("Urumçi",87.62,43.82,3,""),("Ulan Batur",106.9,47.92,8,"MON"),
 ("Kabil",69.17,34.53,6,"AFG"),("Delhi",77.21,28.61,10,""),("Kalküta",88.36,22.57,8,""),("Karaçi",67.0,24.86,5,""),("Vladivostok",131.9,43.12,8,""),("Habarovsk",135.08,48.48,4,""),
 ("İrkutsk",104.3,52.29,4,""),("Novosibirsk",82.9,55.03,6,""),("Omsk",73.37,54.99,4,""),("Taşkent",69.24,41.30,5,""),("Riyad",46.72,24.63,8,"SAU"),
 ("Ufa",55.97,54.74,4,""),("Perm",56.25,58.01,4,""),("Aşkabat",58.38,37.96,3,""),("Kuveyt",47.98,29.37,3,""),("Petrozavodsk",34.35,61.78,3,""),
 ("Rio de Janeiro",-43.2,-22.9,15,"BRA"),("São Paulo",-46.6,-23.55,12,""),("Recife",-34.9,-8.05,5,""),("Buenos Aires",-58.4,-34.6,15,"ARG"),("Córdoba",-64.2,-31.4,4,""),
 ("Santiago",-70.65,-33.45,10,"CHL"),("Lima",-77.03,-12.05,10,"PER"),("Bogotá",-74.07,4.7,10,"COL"),("Panama",-79.52,8.98,5,""),("Caracas",-66.9,10.5,8,"VEN"),
 ("La Paz",-68.15,-16.5,6,"BOL"),("Asunción",-57.6,-25.3,5,"PAR"),("Montevideo",-56.2,-34.9,6,"URU"),("Quito",-78.5,-0.2,5,"ECU"),("Havana",-82.4,23.1,8,"CUB"),
 ("Port-au-Prince",-72.3,18.55,4,"HAI"),("Guatemala",-90.5,14.6,5,"CEN"),
 ("Addis Ababa",38.74,9.03,8,"ETH"),("Monrovia",-10.8,6.3,4,"LIB"),("Pretoria",28.19,-25.75,8,"SAF"),("Cape Town",18.42,-33.92,6,""),("Johannesburg",28.04,-26.2,6,""),
 ("Lagos",3.4,6.45,6,""),("Accra",-0.2,5.6,3,""),("Hartum",32.53,15.6,5,""),("Nairobi",36.82,-1.29,5,""),("Darüsselam",39.28,-6.8,3,""),("Léopoldville",15.3,-4.32,5,""),
 ("Luanda",13.23,-8.84,3,""),("Lourenço Marques",32.57,-25.97,3,""),("Dakar",-17.45,14.7,5,""),("Tananarive",47.5,-18.9,3,""),("Asmara",38.93,15.33,5,""),("Mogadişu",45.34,2.04,3,""),
 ("Canberra",149.13,-35.28,8,"AST"),("Sydney",151.2,-33.87,10,""),("Melbourne",144.96,-37.81,8,""),("Perth",115.86,-31.95,4,""),("Brisbane",153.03,-27.47,4,""),("Darwin",130.84,-12.46,3,""),
 ("Wellington",174.78,-41.29,6,"NZL"),("Auckland",174.76,-36.85,4,""),("Port Moresby",147.18,-9.44,3,""),
 ("Bangkok",100.5,13.75,10,"SIA"),("Singapur",103.85,1.29,10,""),("Kuala Lumpur",101.69,3.14,4,""),("Batavia",106.85,-6.2,10,""),("Surabaya",112.75,-7.25,4,""),("Manila",120.98,14.6,8,""),
 ("Saygon",106.66,10.78,6,""),("Hanoi",105.83,21.03,5,""),("Rangun",96.16,16.8,5,""),("Bombay",72.88,19.07,10,""),("Madras",80.27,13.08,5,""),("Colombo",79.86,6.93,4,""),
 ("Sana",44.2,15.35,4,"YEM"),("Aden",45.03,12.8,4,""),("Muskat",58.4,23.6,3,""),("Reykjavik",-21.9,64.14,4,""),("Nuuk",-51.7,64.18,2,""),("Anchorage",-149.9,61.2,3,""),("Honolulu",-157.86,21.3,6,""),
 ("Winnipeg",-97.14,49.9,3,""),("Calgary",-114.07,51.05,3,""),("Yakutsk",129.73,62.03,3,""),("Magadan",150.8,59.57,3,""),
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

# ---------------- yukseklik (NASA topografya) ----------------
Image.MAX_IMAGE_PIXELS = None
def sample(img, lon, lat):
    h_, w_ = img.shape[:2]
    x = (lon + 180.0) / 360.0 * w_ - 0.5; y = (90.0 - lat) / 180.0 * h_ - 0.5
    co = [np.clip(y, 0, h_ - 1), np.mod(x, w_)]
    if img.ndim == 2: return ndimage.map_coordinates(img, co, order=1, mode='nearest')
    return np.dstack([ndimage.map_coordinates(img[..., c], co, order=1, mode='nearest') for c in range(img.shape[2])])
topo = np.array(Image.open(os.path.join(DEM, 'earth-topology.png')).convert('L'), np.float32) / 255.0
marble = np.array(Image.open(os.path.join(DEM, 'earth-blue-marble.jpg')).convert('RGB'), np.float32)
HS = 4; HW = WIDTH // HS; HH = HEIGHT // HS
gx, gy = np.meshgrid(np.arange(HW), np.arange(HH))
glon = x2lon(gx * HS + HS / 2); glat = y2lat(gy * HS + HS / 2)
E = sample(topo, glon, glat)
H = np.clip(E * 1.15, 0, 1) ** 0.75          # alcak arazi de hafif secilsin
H = ndimage.gaussian_filter(H, 0.9).astype(np.float32)
sub = ids[HS // 2::HS, HS // 2::HS][:HH, :HW]
H = np.where(sub > 0, H, 0).astype(np.float32)
H8 = (np.clip(H, 0, 1) * 255).astype(np.uint8)
lx, ly = np.meshgrid(np.arange(0, WIDTH, 2), np.arange(0, HEIGHT, 2))
LLON = x2lon(lx + 1.0); LLAT = y2lat(ly + 1.0)
COL = sample(marble, LLON, LLAT).astype(np.float32)

# ---------------- terrain ----------------
COLq = COL[::2, ::2][:HH, :HW]
def terrain_for(p):
    m = (sub == p['id'])
    if not m.any():
        ys_, xs_ = np.nonzero(ids == p['id'])
        lon = float(x2lon(xs_.mean())); lat = float(y2lat(ys_.mean()))
        return 0, lon, lat
    ph = float(E[m].mean())
    yy, xx = np.nonzero(m); lon = float(x2lon(xx.mean() * HS)); lat = float(y2lat(yy.mean() * HS))
    r, g, b_ = [float(v) for v in np.median(COLq[m[:COLq.shape[0], :COLq.shape[1]]], axis=0)]
    if ph >= 0.36 or (p['tag'] in ('SWI',) ): return 3, lon, lat
    if ph >= 0.16: return 2, lon, lat
    if r > 105 and r > g * 1.08 and g > b_ and abs(lat) < 48: return 4, lon, lat
    if (23 <= lon <= 31 and 51.3 <= lat <= 53.2) or (28.5 <= lon <= 29.8 and 44.5 <= lat <= 45.5) or (46.5<=lon<=48 and 30<=lat<=32): return 5, lon, lat
    if p['vp'] >= 15 and p['area'] < 25000: return 6, lon, lat
    if (g >= r * 1.02 and g < 62) or lat >= 58: return 1, lon, lat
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
 ("Norveç Denizi",[(2,65),(-8,66)]),("Barents Denizi",[(35,70.5),(20,70.8)]),("Baltık Denizi",[(19,56),(20,59.5)]),("Sibirya Denizi",[(70,74)]),
 ("Batı Akdeniz",[(4,39),(7,38)]),("Tiren Denizi",[(12,39.8)]),("Adriyatik",[(15,43)]),("Orta Akdeniz",[(17,35),(15,34)]),("Ege Denizi",[(25,38.5)]),("Doğu Akdeniz",[(29,33.5),(33,33)]),
 ("Karadeniz",[(34,43.3)]),("Kızıldeniz",[(36.5,25),(38,22.5)]),("Basra Körfezi",[(51,27)]),("Umman Denizi",[(62,23)]),
 ("Sarı Deniz",[(123,36)]),("Doğu Çin Denizi",[(125,29)]),("Güney Çin Denizi",[(117,22.3)]),("Japon Denizi",[(134,39.5)]),("Ohotsk Denizi",[(145,55),(146,50)]),
 ("Japonya Güneyi",[(135,30),(142,28)]),("Japonya Doğusu",[(145,37),(146,42)]),("Batı Pasifik",[(146,25)]),
 ("Orta Pasifik",[(-160,35),(-145,30)]),("Hawaii Suları",[(-155,16),(-170,22)]),("Alaska Körfezi",[(-145,54)]),("Bering Denizi",[(-175,57),(175,58)]),
 ("Batı Orta Pasifik",[(165,25),(175,15)]),("Filipin Denizi",[(132,17)]),("Mercan Denizi",[(155,-18)]),("Tasman Denizi",[(160,-40)]),("Güney Pasifik",[(-140,-25),(-120,-40)]),
 ("Doğu Pasifik",[(-105,5),(-110,15)]),("Peru Açıkları",[(-85,-15),(-80,-35)]),("Güney Atlantik",[(-20,-30),(-10,-45)]),("Brezilya Açıkları",[(-35,-20)]),("Arjantin Denizi",[(-55,-45)]),
 ("Ekvator Atlantiği",[(-25,5)]),("Gine Körfezi",[(0,0),(5,-12)]),("Ümit Burnu",[(20,-40)]),("Mozambik Kanalı",[(41,-18)]),("Batı Hint Okyanusu",[(58,-5),(60,8)]),
 ("Orta Hint Okyanusu",[(75,-15),(80,-35)]),("Bengal Körfezi",[(88,14)]),("Doğu Hint Okyanusu",[(100,-20),(110,-40)]),("Java Denizi",[(112,-5)]),("Banda Denizi",[(128,-6)]),
 ("Büyük Avustralya Körfezi",[(132,-38)]),("Hudson Körfezi",[(-85,59)]),("Baffin Denizi",[(-65,73)]),("Grönland Denizi",[(-8,74)]),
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
present = [k for k in range(1, len(SEAS) + 1) if (sea_ids == k).sum() > 200]
smap = np.zeros(len(SEAS) + 1, np.int32)
for i, k in enumerate(present): smap[k] = NP + 1 + i
allids = np.where(ids > 0, ids.astype(np.int32), smap[sea_ids])
extra = {NP + 1 + i: set() for i in range(len(present))}
coastsea = {p_['id']: set() for p_ in outp}
for u, v in adjacency(allids):
    if u <= NP and v > NP: coastsea[u].add(v); extra[v].add(u)
    elif v <= NP and u > NP: coastsea[v].add(u); extra[u].add(v)
    elif u > NP and v > NP: extra[u].add(v); extra[v].add(u)
for y_ in range(0, HEIGHT, 4):
    u, v = int(allids[y_, 0]), int(allids[y_, WIDTH - 1])
    if u > NP and v > NP and u != v: extra[u].add(v); extra[v].add(u)
def link(a, b):
    i = [s_[0] for s_ in SEAS].index(a) + 1; j = [s_[0] for s_ in SEAS].index(b) + 1
    u, v = int(smap[i]), int(smap[j])
    if u and v: extra[u].add(v); extra[v].add(u)
for a, b in [("Karadeniz","Ege Denizi"),("Baltık Denizi","Kuzey Denizi"),("İber Açıkları","Batı Akdeniz"),("Doğu Akdeniz","Kızıldeniz"),("Kızıldeniz","Umman Denizi"),
             ("Basra Körfezi","Umman Denizi"),("Meksika Körfezi","Karayipler"),("Sarı Deniz","Doğu Çin Denizi"),("Japon Denizi","Doğu Çin Denizi"),("Japon Denizi","Japonya Doğusu"),
             ("Güney Çin Denizi","Doğu Çin Denizi"),("Güney Çin Denizi","Java Denizi"),("Güney Çin Denizi","Filipin Denizi"),("Karayipler","Doğu Pasifik"),("Japonya Doğusu","Batı Orta Pasifik"),
             ("Kuzey Pasifik","Orta Pasifik"),("Orta Pasifik","Batı Orta Pasifik"),("Hawaii Suları","Batı Orta Pasifik"),("Alaska Körfezi","Bering Denizi"),("Bering Denizi","Ohotsk Denizi"),
             ("Bering Denizi","Japonya Doğusu"),("Java Denizi","Banda Denizi"),("Java Denizi","Bengal Körfezi"),("Banda Denizi","Mercan Denizi"),("Banda Denizi","Doğu Hint Okyanusu")]:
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

# ---------------- dokular ----------------
# hillshade: gercek topografyadan, kara dokusuna islenir
Ef = sample(topo, LLON, LLAT).astype(np.float32)
Ef = ndimage.gaussian_filter(Ef, 0.7)
dy_, dx_ = np.gradient(Ef)
shade = np.clip(1.0 + (dx_ + dy_) * 7.0, 0.62, 1.38)
landl = (ids[::2, ::2] <= NP)[:COL.shape[0], :COL.shape[1]] & (ids[::2, ::2] > 0)[:COL.shape[0], :COL.shape[1]]
idx_ = ndimage.distance_transform_edt(~landl, return_indices=True, return_distances=False)
tex = np.clip(COL[idx_[0], idx_[1]] * shade[..., None], 0, 255).astype(np.uint8)
far_ = ndimage.distance_transform_edt(~landl) > 10
tex[far_] = (30, 60, 100)
Image.fromarray(tex).save(os.path.join(OUT, 'terrain.jpg.bytes'), 'JPEG', quality=86)
# kiyiya uzaklik (su derinligi ve kopuk): 0 = kiyi, 255 = acik deniz
lm = landl[::2, ::2]
dsea = ndimage.distance_transform_edt(~lm)
Image.fromarray(np.clip(dsea * 255.0 / 40.0, 0, 255).astype(np.uint8)).save(os.path.join(OUT, 'coast.png.bytes'), 'PNG')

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

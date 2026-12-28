#!/usr/bin/env python3
"""Natural Earth 10m (yalniz onemli nehirler) nehirleri -> Assets/Resources/Data/rivers.bytes (harita piksel koordinatlari).
Bicim: int32 adet; her nehir: uint8 sinif, uint16 nokta, (uint16 x, uint16 y)*
Kullanim: generate_rivers.py <ne_10m_rivers_lake_centerlines.geojson> <cikti>"""
import json, struct, sys, math
W_, N_, KX, KY, S_ = -180.0, 78.0, 14.0, 18.7, -56.0
lines = []
for f in json.load(open(sys.argv[1], encoding='utf-8'))['features']:
    g = f['geometry']
    if not g: continue
    rank = int(f['properties'].get('scalerank') or 6)
    if rank > 5: continue
    if 'Lake' in (f['properties'].get('featurecla') or ''): continue
    parts = [g['coordinates']] if g['type'] == 'LineString' else g['coordinates']
    for part in parts:
        pts = []
        for lon, lat in (c[:2] for c in part):
            if not (S_ < lat < N_): continue
            p = ((lon - W_) * KX, (N_ - lat) * KY)
            if not pts or math.dist(p, pts[-1]) > 2.0: pts.append(p)
        if len(pts) > 2: lines.append((0 if rank <= 3 else 1 if rank <= 5 else 2, pts))
with open(sys.argv[2], 'wb') as o:
    o.write(struct.pack('<i', len(lines)))
    for cls, pts in lines:
        o.write(struct.pack('<BH', cls, len(pts)))
        for x, y in pts: o.write(struct.pack('<HH', int(round(x)), int(round(y))))
print(len(lines), 'nehir', sum(len(p) for _, p in lines), 'nokta')
